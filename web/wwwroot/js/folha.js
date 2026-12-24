// A planilha na tela. Cada célula é um campo de texto, e as marcas de caneta mudam sem refazer a tabela:
// se ela fosse refeita, quem está digitando perderia o lugar.
import { achar, contar, el } from "./dom.js";

const LINHAS_POR_VEZ = 150;
const DE_NUMERO = new Set(["dinheiro", "inteiro"]);

let planilha, resultado, aoMudar, mostradas, soProblemas;
let campos = new Map();

export function abrir(nova, mudou) {
  [planilha, aoMudar, resultado, mostradas, soProblemas] = [nova, mudou, null, LINHAS_POR_VEZ, false];
  desenhar();
  achar("rolagem").scrollTo(0, 0);
}

const chave = (linha, celula) => `${linha}:${celula}`;

function campo(linha, celula, rotulo) {
  const entrada = el("input", {
    type: "text", value: planilha.valor(linha, celula), "aria-label": rotulo, autocomplete: "off", spellcheck: "false",
    list: linha === 0 && "colunas-faltando", // no cabeçalho, o navegador oferece os nomes que faltam
    onchange: () => aoMudar([{ linha, celula, depois: entrada.value.trim() }]),
    onkeydown: (e) => {
      if (e.key === "Enter") descer(linha, celula, e.shiftKey ? -1 : 1);
      if (e.key === "Escape") { entrada.value = planilha.valor(linha, celula); entrada.select(); }
    },
  });
  campos.set(chave(linha, celula), entrada);
  return entrada;
}

/** Enter vai para a célula de baixo, como no Excel. */
function descer(linha, celula, passo) {
  const visiveis = linhasNaTela();
  const i = linha === 0 ? -1 : visiveis.findIndex((l) => l.numero === linha);
  const alvo = visiveis[i + passo];
  if (alvo) campos.get(chave(alvo.numero, celula))?.focus();
  else document.activeElement.blur();
}

function linhasFiltradas() {
  if (!soProblemas || !resultado) return planilha.linhas;
  const comProblema = new Set(resultado.achados.map((a) => a.linha));
  return planilha.linhas.filter((l) => comProblema.has(l.numero));
}
const linhasNaTela = () => linhasFiltradas().slice(0, mostradas);

function desenhar() {
  campos = new Map();
  const nome = (i) => planilha.cabecalho[i];
  const largura = (i) => Math.min(26, Math.max(nome(i).length, ...planilha.linhas.slice(0, 300).map((l) => (l.celulas[i] ?? "").length)) + 2);
  const colunas = planilha.cabecalho.map((_, i) => i);

  achar("rolagem").replaceChildren(el("table", null,
    el("thead", null, el("tr", null,
      el("th", { scope: "col", class: "numero" }, el("span", { class: "so-leitor" }, "Linha")),
      colunas.map((i) => el("th", { scope: "col", "--letras": largura(i) }, campo(0, i, `Nome da coluna ${i + 1}`))))),
    el("tbody", null, linhasNaTela().map((l) => el("tr", { "data-linha": l.numero },
      el("th", { scope: "row", class: "numero" }, l.numero),
      colunas.map((i) => el("td", null, campo(l.numero, i, `${nome(i)}, linha ${l.numero}`))))))));
  desenharPe();
  if (resultado) marcar(resultado);
}

function desenharPe() {
  const total = linhasFiltradas().length;
  achar("pe").replaceChildren(...[
    el("label", { class: "filtro" },
      el("input", { type: "checkbox", checked: soProblemas, onchange: (e) => { soProblemas = e.target.checked; mostradas = LINHAS_POR_VEZ; desenhar(); } }),
      "Mostrar só as linhas com problema"),
    el("span", null, total > mostradas ? `${contar(mostradas, "linha", "linhas")} de ${total.toLocaleString("pt-BR")}` : contar(total, "linha", "linhas")),
    total > mostradas && el("button", { type: "button", class: "simples", onclick: () => { mostradas += LINHAS_POR_VEZ; desenhar(); } }, "Mostrar mais linhas"),
  ].filter(Boolean));
}

/** Põe as marcas do resultado novo e tira as antigas. */
export function marcar(novo) {
  resultado = novo;
  achar("colunas-faltando").replaceChildren(...resultado.faltando.map((nome) => el("option", { value: nome })));
  const porCelula = new Map(resultado.achados.map((a) => [chave(a.linha, a.celula), a]).reverse()); // o erro vem antes da dúvida
  const linhasErradas = new Set(resultado.achados.filter((a) => a.gravidade === "erro").map((a) => a.linha));

  for (const [onde, entrada] of campos) {
    const [linha, celula] = onde.split(":").map(Number);
    const achado = porCelula.get(onde);
    const casa = entrada.parentElement;
    casa.className = achado ? achado.gravidade : linha > 0 && planilha.mudada(linha, celula) ? "corrigida" : "";
    casa.classList.toggle("a-direita", DE_NUMERO.has(resultado.colunas[celula]?.tipo));
    casa.classList.toggle("desconhecida", !resultado.colunas[celula]?.id);
    entrada.title = achado?.mensagem ?? "";
    if (achado?.gravidade === "erro") entrada.setAttribute("aria-invalid", "true"); else entrada.removeAttribute("aria-invalid");
    if (document.activeElement !== entrada) entrada.value = planilha.valor(linha, celula);
  }
  for (const tr of achar("rolagem").querySelectorAll("tbody tr")) tr.classList.toggle("com-erro", linhasErradas.has(Number(tr.dataset.linha)));
}

/** Leva até a célula, mesmo que a linha dela ainda não esteja desenhada. */
export function irPara(linha, celula) {
  if (!campos.has(chave(linha, celula ?? 0))) {
    soProblemas = false;
    mostradas = Math.max(mostradas, planilha.linhas.findIndex((l) => l.numero === linha) + 20);
    desenhar();
  }
  const entrada = campos.get(chave(linha, celula ?? 0));
  const calmo = matchMedia("(prefers-reduced-motion: reduce)").matches;
  entrada.scrollIntoView({ block: "center", inline: "center", behavior: calmo ? "auto" : "smooth" });
  entrada.value = planilha.valor(linha, celula ?? 0); // a célula com foco não é atualizada pelo marcar
  entrada.focus({ preventScroll: true });
  entrada.select();
}
