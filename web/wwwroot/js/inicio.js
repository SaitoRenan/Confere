// Junta as partes: abre a planilha, pede a conferência a cada mudança e atualiza a tela.
import * as api from "./api.js";
import { achar, contar, el } from "./dom.js";
import { Planilha, consertosSeguros } from "./estado.js";
import * as folha from "./folha.js";
import * as notas from "./notas.js";
import * as relatorio from "./relatorio.js";

let modelos = [];
let planilha = null;
let nomeDoArquivo = null; // vazio quando é um dos exemplos
let pedidoAtual = null;

const falar = (texto) => { achar("fala").textContent = texto; };
function avisar(texto) {
  achar("aviso").textContent = texto ?? "";
  achar("aviso").hidden = !texto;
}

function mostrarModelos() {
  achar("modelos").replaceChildren(...modelos.map((m) => el("button", {
    type: "button", "aria-pressed": String(m.id === planilha?.modelo), onclick: () => escolher(m.id),
  }, m.nome)));
}

/** Com o arquivo da pessoa aberto, trocar o modelo confere o mesmo arquivo de outro jeito. Nos exemplos, abre outro exemplo. */
async function escolher(modelo) {
  if (!nomeDoArquivo) return abrirExemplo(modelo);
  planilha.modelo = modelo;
  mostrarModelos();
  await conferir();
}

const abrirExemplo = (modelo) => tentar(async () => abrir(await api.ler(await api.exemplo(modelo)), modelo, null));

const abrirArquivo = (arquivo) => tentar(async () => {
  const lido = await api.ler(arquivo);
  await abrir(lido, lido.modelo ?? planilha?.modelo ?? modelos[0].id, arquivo.name);
  if (!lido.modelo) avisar("Não reconheci as colunas. Escolha no alto o modelo mais parecido e troque os nomes das colunas.");
  achar("titulo").focus();
});

async function abrir(lido, modelo, nome) {
  planilha = new Planilha(lido.tabela, modelo);
  nomeDoArquivo = nome;
  mostrarModelos();
  folha.abrir(planilha, corrigir);
  await conferir();
}

async function tentar(acao) {
  avisar(null);
  try { await acao(); } catch (erro) { if (erro.name !== "AbortError") avisar(erro.message); }
}

/** Só vale a última conferência pedida: uma resposta velha não pode apagar as marcas da nova. */
async function conferir() {
  pedidoAtual?.abort();
  const meu = pedidoAtual = new AbortController();
  await tentar(async () => {
    const resultado = await api.conferir(planilha.pedido(), meu.signal);
    resultado.achados = planilha.semAceitas(resultado.achados);
    mostrar(resultado);
  });
}

function corrigir(trocas) {
  if (planilha.corrigir(trocas)) conferir();
}

function mostrar(resultado) {
  const erros = resultado.achados.filter((a) => a.gravidade === "erro").length + resultado.faltando.length;
  const duvidas = resultado.achados.length + resultado.faltando.length - erros;
  const partes = [erros && contar(erros, "erro", "erros"), duvidas && contar(duvidas, "dúvida", "dúvidas")].filter(Boolean);
  const titulo = partes.length ? `Esta planilha tem ${partes.join(" e ")}` : "Planilha conferida, tudo certo";

  achar("titulo").textContent = titulo;
  achar("explicacao").textContent = nomeDoArquivo
    ? `Arquivo ${nomeDoArquivo}.`
    : "É um exemplo. Clique em uma célula marcada para corrigir, ou abra a sua planilha.";
  document.body.classList.toggle("tudo-certo", partes.length === 0);
  falar(`${titulo}. ${contar(resultado.linhasCertas, "linha certa", "linhas certas")}.`);

  const consertos = consertosSeguros(resultado.achados);
  achar("acoes").replaceChildren(
    ...[
      planilha.feitas.length > 0 && el("button", { type: "button", class: "simples", onclick: desfazer }, "Desfazer"),
      consertos.length > 0 && el("button", { type: "button", class: "botao claro", onclick: () => corrigir(consertos) },
        `Aceitar ${contar(consertos.length, "sugestão", "sugestões")}`),
      resultado.linhasCertas > 0 && el("button", { type: "button", class: "botao", onclick: baixar },
        resultado.linhasComErro ? `Baixar ${contar(resultado.linhasCertas, "linha certa", "linhas certas")}` : "Baixar planilha corrigida"),
    ].filter(Boolean));

  folha.marcar(resultado);
  notas.mostrar(resultado, planilha, {
    irPara: folha.irPara, corrigir, aceitar: (achado) => { planilha.aceitar(achado); conferir(); },
  });
  relatorio.mostrar(resultado.relatorio, modelos.find((m) => m.id === planilha.modelo), resultado.linhasComErro);
}

function desfazer() {
  const [primeira] = planilha.desfazer();
  conferir();
  if (primeira) folha.irPara(primeira.linha, primeira.celula);
}

const baixar = () => tentar(async () => {
  const endereco = URL.createObjectURL(await api.exportar(planilha.pedido()));
  const nome = (nomeDoArquivo ?? `${planilha.modelo}.csv`).replace(/\.[^.]+$/, "");
  el("a", { href: endereco, download: `${nome}-conferida.csv` }).click();
  setTimeout(() => URL.revokeObjectURL(endereco), 10_000);
  falar("Planilha baixada.");
});

achar("arquivo").addEventListener("change", (e) => {
  const [arquivo] = e.target.files;
  e.target.value = ""; // para dar para abrir o mesmo arquivo de novo, depois de mexer nele
  if (arquivo) abrirArquivo(arquivo);
});

// Soltar o arquivo em qualquer lugar da página. Sem o preventDefault, o navegador sairia do site para abrir o arquivo.
const temArquivo = (e) => e.dataTransfer?.types.includes("Files");
addEventListener("dragover", (e) => { if (temArquivo(e)) { e.preventDefault(); achar("solte").hidden = false; } });
addEventListener("dragleave", (e) => { if (!e.relatedTarget) achar("solte").hidden = true; });
addEventListener("drop", (e) => {
  if (!temArquivo(e)) return;
  e.preventDefault();
  achar("solte").hidden = true;
  abrirArquivo(e.dataTransfer.files[0]);
});

await tentar(async () => {
  modelos = await api.modelos();
  await abrirExemplo(modelos[0].id);
});
