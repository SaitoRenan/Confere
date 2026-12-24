// Os três pedidos ao servidor. Quando algo dá errado, a mensagem do erro já é a que a pessoa vai ler.

async function pedir(caminho, opcoes) {
  let resposta;
  try {
    resposta = await fetch(caminho, opcoes);
  } catch (erro) {
    if (erro.name === "AbortError") throw erro;
    throw new Error("Sem conexão com o servidor. Confira a internet e tente de novo.");
  }
  if (resposta.ok) return resposta;
  if (resposta.status === 429) throw new Error("O site está cheio agora. Espere um pouco e tente de novo.");
  const problema = await resposta.json().catch(() => null);
  throw new Error(problema?.detail ?? "O servidor não conseguiu responder. Tente de novo.");
}

const emJson = (corpo, sinal) => ({
  method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(corpo), signal: sinal,
});

export const modelos = async () => (await pedir("api/modelos")).json();
export const conferir = async (pedido, sinal) => (await pedir("api/conferir", emJson(pedido, sinal))).json();
export const exportar = async (pedido) => (await pedir("api/exportar", emJson(pedido))).blob();
export const exemplo = async (modelo) => (await pedir(`exemplos/${modelo}.csv`)).blob();

const TAMANHO_MAXIMO = 2 * 1024 * 1024; // o servidor confere de novo; aqui é para nem gastar o envio

export async function ler(arquivo) {
  if (arquivo.size > TAMANHO_MAXIMO) throw new Error("O arquivo passa de 2 MB. Divida em partes menores.");
  const forma = new FormData();
  forma.append("arquivo", arquivo, arquivo.name ?? "planilha.csv");
  return (await pedir("api/ler", { method: "POST", body: forma })).json();
}
