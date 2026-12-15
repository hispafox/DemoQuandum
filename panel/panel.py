"""Guarda en panel/estado.json lo que hace cada agente, a partir de los registros de Claude Code.

Uso: python panel/panel.py            (se queda vigilando; Ctrl+C para salir)
     python panel/panel.py --una-vez  (lo genera una vez y termina)

Escribe también estado.js, con los mismos datos, porque un navegador no deja que una
página abierta desde el disco lea un JSON. Solo guarda nombres de archivo, mensajes de
commit y descripciones de las acciones: nunca contenido ni comandos.

Cada ejecución terminada se conserva en panel/sesiones/, aunque Claude Code borre sus registros.
"""
import glob, json, os, re, subprocess, sys, time
from datetime import datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(AQUI)
NOMBRES = {"analista-requisitos": "analista", "planificador-proyecto": "planificador"}
VEREDICTO = re.compile(r"^\W*(NO CUMPLE|CUMPLE|REQUISITO DUDOSO|NO SE PUDO PROBAR|NO PASA|PASA)\b", re.M)


def carpeta_registros(repo):
    return os.path.join(os.path.expanduser("~"), ".claude", "projects", re.sub(r"[^A-Za-z0-9]", "-", repo))


def epoca(s):
    return int(datetime.fromisoformat(s.replace("Z", "+00:00")).timestamp())


def corto(s, n=110):
    s = " ".join(str(s).split())
    return s if len(s) <= n else s[: n - 1] + "…"


def accion(b):
    e, n = b.get("input", {}), b["name"]
    archivo = re.split(r"[\\/]", e.get("file_path", ""))[-1]
    if n in ("Bash", "PowerShell"):
        return corto(e.get("description") or "Ejecuta un comando")
    return {"Read": f"Lee {archivo}", "Write": f"Escribe {archivo}", "Edit": f"Modifica {archivo}",
            "Grep": "Busca en los archivos", "Glob": "Busca archivos"}.get(n, f"Usa {n}")


def texto(c):
    return c if isinstance(c, str) else "\n".join(x.get("text", "") for x in c or [] if isinstance(x, dict))


def leer(ruta):
    with open(ruta, encoding="utf-8") as h:
        for linea in h:
            try:
                yield json.loads(linea)
            except ValueError:
                pass  # última línea a medio escribir


def tareas_de(pasos, commits):
    """Qué tareas (T-xx) se han desarrollado, con sus intentos y el último veredicto."""
    titulos = {m[1]: m[2] for s in commits if (m := re.match(r"(T-\d+) intento \d+: (.+)", s))}
    tareas, actual = {}, None
    for p in pasos:
        if p["agente"] == "programador":
            m = re.search(r"T-\d+", p["encargo"])
            actual = tareas.setdefault(m[0] if m else "Sin identificar", {"intentos": 0, "resultado": None})
            actual.update(intentos=actual["intentos"] + 1, resultado=None)
        elif p["agente"] in ("verificador", "probador") and actual:
            actual["resultado"] = p["resultado"]
    return [{"id": i, "titulo": titulos.get(i, ""), **t} for i, t in tareas.items()]


def ejecucion(raiz, metas, commits):
    """Resume un orquestador y los agentes que ha llamado. metas: {ruta del .jsonl: metadatos}."""
    ids = {os.path.basename(r)[6:-6]: r for r in metas}
    id_raiz = os.path.basename(raiz)[6:-6]
    hijos = {m.get("toolUseId"): r for r, m in metas.items() if m.get("parentAgentId") == id_raiz and r in ids.values()}
    pasos, eventos, por_llamada, intento, fin = [], [], {}, 0, None

    def paso(ruta, t):
        nonlocal intento
        tipo = metas[ruta]["agentType"]
        intento += tipo == "programador"
        p = {"agente": NOMBRES.get(tipo, tipo), "encargo": corto(metas[ruta].get("description", "")), "intento": intento or None,
             "estado": "en_curso", "resultado": None, "inicio": t, "fin": None, "rastro": os.path.basename(ruta)}
        pasos.append(p)
        eventos.append([t, p["agente"], "inicio", p["encargo"]])
        return p

    def mensajes(ruta):
        for d in leer(ruta):
            if d.get("type") in ("user", "assistant") and d.get("timestamp"):
                yield epoca(d["timestamp"]), d["type"], d.get("message", {})

    def bloques(m):
        c = m.get("content")
        return c if isinstance(c, list) else []

    def informe(ruta):
        """El informe que entrega un agente; llega aparte del resultado de la llamada."""
        return "\n".join(b["input"].get("message", "") for _, _, m in mensajes(ruta) for b in bloques(m)
                         if b.get("type") == "tool_use" and b["name"] == "SubagentHandback")

    principal = None
    for t, quien, m in mensajes(raiz):
        principal = principal or paso(raiz, t)
        for b in bloques(m):
            if b.get("type") == "tool_use" and b["name"] == "Agent":
                if b.get("id") in hijos:
                    por_llamada[b["id"]] = paso(hijos[b["id"]], t)
            elif b.get("type") == "tool_use" and b["name"] == "SubagentHandback":
                fin = t
            elif b.get("type") == "tool_use":
                eventos.append([t, principal["agente"], "accion", accion(b)])
            elif b.get("type") == "tool_result" and b.get("tool_use_id") in por_llamada:
                p = por_llamada[b["tool_use_id"]]
                v = None
                if p["agente"] in ("verificador", "probador"):
                    v = VEREDICTO.search(informe(hijos[b["tool_use_id"]]) or texto(b.get("content")))
                p.update(fin=t, estado="error" if b.get("is_error") else "hecho",
                         resultado="Error" if b.get("is_error") else v[1] if v else "Ha terminado")
                eventos.append([t, p["agente"], "fin", p["resultado"]])
        if quien == "assistant" and m.get("stop_reason") == "end_turn":
            fin = t
    if not principal:
        return None
    for llamada, p in por_llamada.items():
        for t, _, m in mensajes(hijos[llamada]):
            eventos += [[t, p["agente"], "accion", accion(b)] for b in bloques(m)
                        if b.get("type") == "tool_use" and b["name"] not in ("Agent", "SubagentHandback")]
    if fin:
        principal.update(fin=fin, estado="hecho", resultado="Terminado")
        eventos.append([fin, principal["agente"], "fin", "Entrega el informe final"])
    propios = [(t, s) for t, s in commits if principal["inicio"] <= t <= (fin or t)]
    eventos += [[t, "orquestador", "commit", corto(s)] for t, s in propios]
    orden = {"inicio": 0, "fin": 2}
    eventos.sort(key=lambda e: (e[0], orden.get(e[2], 1)))
    return {"id": id_raiz, "encargo": principal["encargo"], "estado": principal["estado"],
            "inicio": principal["inicio"], "fin": fin, "tareas": tareas_de(pasos, [s for _, s in propios]), "pasos": pasos, "eventos": eventos}


def resumir(carpeta, commits):
    metas = {}
    for f in glob.glob(os.path.join(carpeta, "*", "subagents", "agent-*.meta.json")):
        registro = f[:-10] + ".jsonl"
        try:
            with open(f, encoding="utf-8") as h:
                if os.path.exists(registro):
                    metas[registro] = json.load(h)
        except ValueError:
            pass
    r = [ejecucion(x, metas, commits) for x, m in metas.items() if m.get("agentType") == "orquestador"]
    return sorted((e for e in r if e), key=lambda e: -e["inicio"])


def conservar(ejecuciones, carpeta):
    """Guarda las ejecuciones terminadas y devuelve todas, también las que ya no tienen registro."""
    os.makedirs(carpeta, exist_ok=True)
    guardadas = {}
    for f in glob.glob(os.path.join(carpeta, "*.json")):
        with open(f, encoding="utf-8") as h:
            e = json.load(h)
        guardadas[e["id"]] = e
    for e in ejecuciones:
        anterior = guardadas.get(e["id"])
        if anterior and len(anterior["eventos"]) >= len(e["eventos"]):
            continue
        guardadas[e["id"]] = e
        if e["fin"]:
            nombre = "-".join([datetime.fromtimestamp(e["inicio"]).strftime("%Y%m%d-%H%M%S"), *(t["id"] for t in e["tareas"])])
            escribir(os.path.join(carpeta, nombre.replace(" ", "-") + ".json"), json.dumps(e, ensure_ascii=False, indent=1))
    return sorted(guardadas.values(), key=lambda e: -e["inicio"])


def commits_de(repo):
    r = subprocess.run(["git", "-C", repo, "log", "-200", "--format=%ct|%s"], capture_output=True, text=True, encoding="utf-8")
    return [(int(t), s) for t, s in (l.split("|", 1) for l in r.stdout.splitlines())]


def escribir(ruta, contenido):
    with open(ruta + ".tmp", "w", encoding="utf-8") as h:
        h.write(contenido)
    for _ in range(20):
        try:
            return os.replace(ruta + ".tmp", ruta)
        except PermissionError:  # el navegador lo está leyendo
            time.sleep(0.05)


def main():
    carpeta = carpeta_registros(REPO)
    while True:
        datos = {"actualizado": int(time.time()), "ejecuciones": conservar(resumir(carpeta, commits_de(REPO)), os.path.join(AQUI, "sesiones"))}
        escribir(os.path.join(AQUI, "estado.json"), json.dumps(datos, ensure_ascii=False, indent=1))
        escribir(os.path.join(AQUI, "estado.js"), "recibir(" + json.dumps(datos, ensure_ascii=False) + ")")
        if "--una-vez" in sys.argv:
            break
        time.sleep(2)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        pass
