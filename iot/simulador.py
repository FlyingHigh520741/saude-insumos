import random
import sys
import time
import argparse
import json
import urllib.error
import urllib.request

SENSORES = [
    {"codigo": "UBS01-GEL-TEMP", "tipo": "TEMPERATURA", "minimo": 2.0, "maximo": 8.0, "medida": "°C"},
    {"codigo": "UBS01-FARM-UMID", "tipo": "UMIDADE", "minimo": 30.0, "maximo": 65.0, "medida": "%"},
    {"codigo": "UBS02-GEL-TEMP",  "tipo": "TEMPERATURA", "minimo": 2.0,  "maximo": 8.0, "medida": "°C"},
    {"codigo": "UBS02-FARM-TEMP", "tipo": "TEMPERATURA", "minimo": 15.0, "maximo": 30.0, "medida": "°C"},
    {"codigo": "ONG03-DEP-TEMP",  "tipo": "TEMPERATURA", "minimo": 10.0, "maximo": 30.0, "medida": "°C"},
    {"codigo": "ONG03-DEP-UMID",  "tipo": "UMIDADE",     "minimo": 30.0, "maximo": 70.0, "medida": "%"},
]

INTERVALO_SEGUNDOS = 3
API_URL = "http://localhost:5035/api/leituras"


def gerar_valor(sensor, em_falha=False, abaixo=False):
    """Normal: perto do meio da faixa segura. Em falha: passa do máximo (ou fica abaixo do mínimo)."""
    if em_falha and abaixo:
        # Simula geladeira desregulada congelando o conteúdo: de 1 a 3 abaixo do limite mínimo
        return round(sensor["minimo"] - random.uniform(1, 3), 2)
    if em_falha:
        # Simula porta da geladeira aberta: de 1 a 3 acima do limite máximo
        return round(sensor["maximo"] + random.uniform(1, 3), 2)
    meio = (sensor["minimo"] + sensor["maximo"]) / 2
    variacao = (sensor["maximo"] - sensor["minimo"]) / 4
    return round(meio + random.uniform(-variacao, variacao), 2)

def enviar_leitura(sensor, valor):
    """Envia a leitura para a API. Devolve a resposta (dicionário) ou None se der erro."""
    corpo = json.dumps({"valor": valor}).encode("utf-8")
    requisicao = urllib.request.Request(
        API_URL,
        data=corpo,
        method="POST",
        headers={
            "Content-Type": "application/json",
            # Cada sensor se identifica com a própria chave (no seed: "dev-" + código)
            "X-Chave-Dispositivo": "dev-" + sensor["codigo"],
        },
    )
    try:
        with urllib.request.urlopen(requisicao, timeout=5) as resposta:
            return json.loads(resposta.read().decode("utf-8"))
    except urllib.error.HTTPError as erro:
        print(f'  ERRO {erro.code} ao enviar {sensor["codigo"]}: {erro.read().decode("utf-8")}')
    except urllib.error.URLError:
        print("  API fora do ar. Confira se ela está rodando (dotnet run).")
    return None


def ler_argumentos():
    parser = argparse.ArgumentParser(description="Simulador dos sensores de temperatura e umidade.")
    parser.add_argument("--falha", metavar="CODIGO",
                        help="código do sensor que vai sair da faixa segura (ex.: UBS01-GEL-TEMP)")
    parser.add_argument("--abaixo", action="store_true",
                        help="com --falha: o sensor fica abaixo do mínimo em vez de acima do máximo")
    parser.add_argument("--ciclos", type=int, metavar="N",
                        help="para sozinho depois de N rodadas de leituras (sem isso, roda até Ctrl+C)")
    return parser.parse_args()


def main():
    # Garante que acentos e o emoji do alerta saiam certos mesmo com a saída redirecionada para arquivo
    sys.stdout.reconfigure(encoding="utf-8")
    args = ler_argumentos()
    codigos = [s["codigo"] for s in SENSORES]
    if args.falha and args.falha not in codigos:
        print(f"Sensor '{args.falha}' não existe. Use um destes: {', '.join(codigos)}")
        return
    if args.abaixo and not args.falha:
        print("--abaixo só vale junto com --falha CODIGO.")
        return

    print("Simulador iniciado. Ctrl+C para parar.")
    if args.falha:
        direcao = "abaixo do mínimo" if args.abaixo else "acima do máximo"
        print(f"Modo falha: {args.falha} vai sair da faixa segura ({direcao}).")

    ciclo = 0
    try:
        while args.ciclos is None or ciclo < args.ciclos:
            ciclo += 1
            for sensor in SENSORES:
                em_falha = sensor["codigo"] == args.falha
                valor = gerar_valor(sensor, em_falha, args.abaixo)
                resposta = enviar_leitura(sensor, valor)
                aviso = ""
                if resposta is not None and not resposta["dentroDaFaixa"]:
                    aviso = "  <-- FORA DA FAIXA"
                if resposta is not None and resposta["novoAlerta"]:
                    aviso += f'  🚨 ALERTA ABERTO #{resposta["alertaAbertoId"]}'
                print(f'{sensor["codigo"]:<16} {sensor["tipo"]:<12} {valor:>6.2f} {sensor["medida"]}{aviso}')

            print("-" * 44)
            if args.ciclos is None or ciclo < args.ciclos:
                time.sleep(INTERVALO_SEGUNDOS)
        print("Simulador encerrado.")
    except KeyboardInterrupt:
        print("\nSimulador encerrado.")


if __name__ == "__main__":
    main()