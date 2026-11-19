# Simulação de IoT: sensores de temperatura e umidade

> Parte 6 da entrega. Código em [`iot/simulador.py`](../../iot/simulador.py); regra de alerta em [`LeituraService.cs`](../../api/src/SaudeInsumos.Api/Services/LeituraService.cs).

## Por que sensores

Vacina, insulina e alimento estragam quando ficam fora da temperatura ou da umidade certas, e muitas vezes ninguém percebe a tempo. Um lote de vacinas que passou a noite fora de 2 a 8 °C precisa ser descartado. Para o cidadão, o resultado é chegar ao posto e não encontrar o que precisava. Os sensores avisam o gestor da unidade assim que um local de armazenamento sai da faixa segura, enquanto ainda dá para salvar o estoque.

## Os sensores

São 6 sensores simulados, em 3 unidades. Dois tipos de medida:

- **Temperatura**, em °C, em geladeiras, farmácias e depósitos.
- **Umidade relativa do ar**, em %, em farmácias e depósitos.

| Sensor | Unidade | Local | Mede | Faixa segura | Por que essa faixa |
|---|---|---|---|---|---|
| `UBS01-GEL-TEMP` | UBS Vila Esperança | Geladeira de vacinas e insulina | Temperatura | 2 a 8 °C | Faixa de conservação de vacinas e insulina do *Manual de Rede de Frio* do Ministério da Saúde. Acima de 8 °C a vacina perde potência; abaixo de 2 °C pode congelar e ser inutilizada. |
| `UBS01-FARM-UMID` | UBS Vila Esperança | Farmácia, prateleiras | Umidade | 30 a 65 % | Referência adotada pelo projeto. Umidade alta amolece comprimidos e cápsulas e favorece mofo nas embalagens; ar muito seco também degrada alguns produtos. |
| `UBS02-GEL-TEMP` | UBS Jardim das Flores | Geladeira de vacinas e insulina | Temperatura | 2 a 8 °C | Mesma da geladeira da UBS 1. |
| `UBS02-FARM-TEMP` | UBS Jardim das Flores | Farmácia, ambiente | Temperatura | 15 a 30 °C | "Temperatura ambiente" da *Farmacopeia Brasileira*, condição de guarda da maioria dos medicamentos que não vão à geladeira. |
| `ONG03-DEP-TEMP` | ONG Mesa Solidária | Depósito de alimentos | Temperatura | 10 a 30 °C | Referência adotada pelo projeto para alimentos secos da cesta básica (arroz, feijão, leite em pó). Calor acelera ranço e infestação. |
| `ONG03-DEP-UMID` | ONG Mesa Solidária | Depósito de alimentos | Umidade | 30 a 70 % | Referência adotada pelo projeto. Acima de 70 % os grãos e farinhas mofam e empedram. |

As faixas ficam no banco, na tabela `sensor` (colunas `limite_minimo` e `limite_maximo`), e não no código. Numa operação real, cada unidade ajusta a faixa do próprio sensor conforme o que guarda ali, sem mexer na API.

## Como funciona

```
 Simulador (Python)            API (ASP.NET Core)                      Banco (PostgreSQL)        App (gestor)
 ──────────────────            ──────────────────                      ──────────────────        ────────────
 a cada 3 s, cada sensor ──▶ POST /api/leituras
 gera um valor                 cabeçalho X-Chave-Dispositivo
                               │
                               ├─ 1. identifica o sensor pela chave ─▶ sensor (hash da chave)
                               │     chave errada ou ausente: 401
                               ├─ 2. compara o valor com a faixa  ◀── limite_minimo/maximo
                               ├─ 3. grava a leitura ──────────────▶ leitura
                               └─ 4. fora da faixa e sem alerta
                                     aberto nesse sensor? ─────────▶ alerta (ABERTO)
                                                                            │
                                                     GET /api/alertas ◀─────┴──── aba "Alertas"
                                                     PUT /api/alertas/{id}/resolver ◀── "Marcar como resolvido"
```

1. **Envio.** O simulador manda `{"valor": 9.4}` para `POST /api/leituras`. Cada sensor se identifica com a própria chave no cabeçalho `X-Chave-Dispositivo`, não com login de usuário. O banco guarda só o hash SHA-256 da chave; nos dados de demonstração a chave é `dev-` + código do sensor.
2. **Decisão.** Quem decide se a leitura está fora da faixa é a API, usando os limites do banco. O simulador tem uma cópia das faixas só para gerar valores plausíveis; mudar essa cópia não muda nenhum alerta.
3. **Alerta.** Leitura acima do máximo abre um alerta `ACIMA_DO_LIMITE`; abaixo do mínimo, `ABAIXO_DO_LIMITE`. Se o sensor já tem um alerta aberto, as leituras seguintes são gravadas, mas não abrem outro: 10 leituras seguidas fora da faixa geram 1 alerta, não 10.
4. **App.** O gestor da unidade vê o alerta na aba **Alertas** do app, com o sensor, o local, o valor lido e a faixa segura. Depois de agir (fechar a porta da geladeira, mover o estoque), toca em **Marcar como resolvido**. Se o problema continuar, a próxima leitura fora da faixa abre um alerta novo.
5. **Quem vê o quê.** O gestor vê e resolve só os alertas da própria unidade; o admin vê todos; o cidadão não vê alertas. Detalhes em [`permissoes.md`](../seguranca/permissoes.md).

A resposta da API diz ao simulador o que aconteceu (`dentroDaFaixa`, `novoAlerta`, `alertaAbertoId`). Por isso o terminal do simulador mostra `FORA DA FAIXA` e `ALERTA ABERTO #n` na hora.

## Como influencia o sistema

| Situação | O que o sistema faz |
|---|---|
| Leitura dentro da faixa | Grava a leitura. Nada muda para o usuário. |
| Primeira leitura fora da faixa | Grava a leitura e abre um alerta para o gestor da unidade. |
| Leituras seguintes fora da faixa, alerta ainda aberto | Grava as leituras, sem alerta duplicado. |
| Gestor resolve o alerta | O alerta sai da lista do app com data e autor da resolução. |
| Sensor continua fora da faixa depois de resolvido | Abre um alerta novo. |
| Chave do sensor errada ou ausente | 401. A leitura é recusada e não revela quais sensores existem. |
| Valor ausente ou impossível (fora de -100 a 200) | 400 com a mensagem de validação. |

## Como reproduzir

Com a API rodando (README, seção 2), em outro terminal, na raiz do projeto:

```bash
python iot/simulador.py                                        # todos os sensores dentro da faixa
python iot/simulador.py --falha UBS01-GEL-TEMP                 # geladeira da UBS 1 acima de 8 °C
python iot/simulador.py --falha UBS02-GEL-TEMP --abaixo        # geladeira da UBS 2 abaixo de 2 °C
python iot/simulador.py --falha ONG03-DEP-UMID --ciclos 3      # 3 rodadas e para sozinho
```

Para ver o alerta no app, entre como `gestor.ubs@saudeinsumos.org` (senha `Senha@123`), rode o simulador com `--falha UBS01-GEL-TEMP` e abra a aba **Alertas**.

## Evidências

| Teste | O que mostra | Evidência |
|---|---|---|
| Geladeira acima do limite | O depósito da ONG passa de 30 °C: a 1ª leitura abre o alerta, as seguintes não duplicam | [05-simulador-abre-alerta.png](../evidencias/05-simulador-abre-alerta.png) |
| Alerta depois de resolvido | Depois que a gestora resolve, a próxima leitura fora da faixa abre um alerta novo | [06-simulador-alerta-apos-resolver.png](../evidencias/06-simulador-alerta-apos-resolver.png) |
| Abaixo do limite | Geladeira da UBS 2 a 0,85 °C abre um alerta `ABAIXO_DO_LIMITE` | [08-simulador-abaixo-do-limite.log](../evidencias/08-simulador-abaixo-do-limite.log) |
| Sensor → API → app | A gestora vê o alerta da geladeira no app e o resolve | [app/17-alerta-do-sensor.png](../evidencias/app/17-alerta-do-sensor.png), [app/18-alerta-resolvido.png](../evidencias/app/18-alerta-resolvido.png) |
