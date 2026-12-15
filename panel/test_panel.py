"""python -m unittest discover panel"""
import json, os, tempfile, unittest
import panel


def linea(s, tipo, *bloques, **mas):
    return {"type": tipo, "timestamp": f"2026-12-15T10:00:{s:02}Z", "message": {"content": list(bloques), **mas}}


def usa(nombre, id="x", **entrada):
    return {"type": "tool_use", "name": nombre, "id": id, "input": entrada}


def resultado(id, texto):
    return {"type": "tool_result", "tool_use_id": id, "content": [{"type": "text", "text": texto}]}


class PanelTest(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.dir = os.path.join(self.tmp.name, "sesion", "subagents")
        os.makedirs(self.dir)

    def agente(self, id, tipo, lineas, resto="", **meta):
        with open(os.path.join(self.dir, f"agent-{id}.meta.json"), "w", encoding="utf-8") as h:
            json.dump({"agentType": tipo, "description": tipo, **meta}, h)
        with open(os.path.join(self.dir, f"agent-{id}.jsonl"), "w", encoding="utf-8") as h:
            h.write("".join(json.dumps(l) + "\n" for l in lineas) + resto)

    def test_intentos_veredictos_y_commits(self):
        orq = [linea(0, "user")]
        for n, (prog, ver, v) in enumerate([("p1", "v1", "NO CUMPLE"), ("p2", "v2", "CUMPLE")]):
            s = 1 + n * 10
            orq += [linea(s, "assistant", usa("Agent", prog)), linea(s + 3, "user", resultado(prog, "CUMPLE todo")),
                    linea(s + 4, "assistant", usa("Agent", ver)), linea(s + 6, "user", resultado(ver, f"{v}\n\ntabla"))]
            self.agente(prog, "programador", [linea(s + 1, "assistant", usa("Edit", file_path="C:\\a\\B.cs"))], parentAgentId="o", toolUseId=prog)
            self.agente(ver, "verificador", [linea(s + 5, "user")], parentAgentId="o", toolUseId=ver)
        orq.append(linea(30, "assistant", stop_reason="end_turn"))
        self.agente("o", "orquestador", orq)
        t0 = panel.epoca("2026-12-15T10:00:00Z")
        e, = panel.resumir(self.tmp.name, [(t0 + 5, "T-01 intento 1"), (t0 - 5, "anterior")])
        self.assertEqual([(p["agente"], p["intento"], p["resultado"]) for p in e["pasos"]],
                         [("orquestador", None, "Terminado"), ("programador", 1, "Ha terminado"), ("verificador", 1, "NO CUMPLE"),
                          ("programador", 2, "Ha terminado"), ("verificador", 2, "CUMPLE")])
        self.assertEqual(e["estado"], "hecho")
        self.assertEqual([(t["intentos"], t["resultado"]) for t in e["tareas"]], [(2, "CUMPLE")])
        self.assertIn([t0 + 2, "programador", "accion", "Modifica B.cs"], e["eventos"])
        self.assertEqual([x[3] for x in e["eventos"] if x[2] == "commit"], ["T-01 intento 1"])

    def test_veredicto_entregado_aparte(self):
        self.agente("o", "orquestador", [linea(0, "assistant", usa("Agent", "v")), linea(5, "user", resultado("v", "El informe se ha entregado aparte"))])
        self.agente("v", "verificador", [linea(3, "assistant", usa("SubagentHandback", message="NO CUMPLE\n\nCUMPLE en parte"))],
                    parentAgentId="o", toolUseId="v")
        e, = panel.resumir(self.tmp.name, [])
        self.assertEqual(e["pasos"][1]["resultado"], "NO CUMPLE")

    def test_tareas_con_titulo_y_ultimo_veredicto(self):
        p = lambda a, e, r=None: {"agente": a, "encargo": e, "resultado": r}
        t = panel.tareas_de([p("programador", "Desarrollar T-02"), p("verificador", "", "CUMPLE"), p("probador", "", "NO PASA"),
                             p("programador", "T-03")], ["T-02 intento 1: copiar el Excel", "Otro commit"])
        self.assertEqual(t, [{"id": "T-02", "titulo": "copiar el Excel", "intentos": 1, "resultado": "NO PASA"},
                             {"id": "T-03", "titulo": "", "intentos": 1, "resultado": None}])

    def test_una_sesion_terminada_se_conserva_sin_su_registro(self):
        e = {"id": "o", "inicio": 1, "fin": 9, "tareas": [{"id": "T-02"}], "eventos": [[1, "orquestador", "inicio", ""]]}
        en_curso = {**e, "id": "x", "inicio": 2, "fin": None}
        carpeta = os.path.join(self.tmp.name, "sesiones")
        self.assertEqual(len(panel.conservar([e, en_curso], carpeta)), 2)
        self.assertEqual(panel.conservar([], carpeta), [e])
        self.assertTrue(os.listdir(carpeta)[0].endswith("-T-02.json"))

    def test_en_curso_con_linea_a_medias_y_sin_filtrar_comandos(self):
        self.agente("o", "orquestador", [linea(0, "user"), linea(1, "assistant", usa("Bash", command="echo secreto"))], resto='{"type":"assi')
        e, = panel.resumir(self.tmp.name, [])
        self.assertEqual((e["estado"], e["fin"]), ("en_curso", None))
        self.assertNotIn("secreto", json.dumps(e))


if __name__ == "__main__":
    unittest.main()
