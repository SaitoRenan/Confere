// As correções na margem: uma nota por problema, com o botão que resolve quando existe sugestão.
import { achar, el } from "./dom.js";

const NOTAS_NA_TELA = 100;

export function mostrar(resultado, planilha, acoes) {
  const lista = achar("notas");
  const focada = document.activeElement?.closest?.("#notas li")?.dataset.posicao;
  const achados = resultado.achados;

  const faltam = resultado.faltando;
  const faltando = faltam.length === 0 ? [] : [el("li", { class: "nota erro" },
    el("p", { class: "onde" }, `${faltam.length === 1 ? "Falta a coluna" : "Faltam as colunas"} ${new Intl.ListFormat("pt-BR").format(faltam)}`),
    el("p", null, "Se estão na planilha com outro nome, troque o nome na primeira linha dela."))];

  lista.replaceChildren(...faltando, ...achados.slice(0, NOTAS_NA_TELA).map((a, i) => {
    const coluna = a.celula === null ? null : planilha.cabecalho[a.celula];
    return el("li", { class: `nota ${a.gravidade}`, "data-posicao": i },
      el("button", { type: "button", class: "onde", onclick: () => acoes.irPara(a.linha, a.celula) },
        `Linha ${a.linha}${coluna ? `, ${coluna}` : ""}`),
      el("p", null, a.mensagem),
      el("div", { class: "consertos" },
        a.sugestao && el("button", { type: "button", class: "conserto", onclick: () => acoes.corrigir([{ linha: a.linha, celula: a.celula, depois: a.sugestao }]) },
          `Trocar por ${a.sugestao}`),
        a.gravidade === "duvida" && el("button", { type: "button", class: "simples", onclick: () => acoes.aceitar(a) }, "Está certo")));
  }));

  if (achados.length > NOTAS_NA_TELA)
    lista.append(el("li", { class: "nota" }, el("p", null, `E mais ${(achados.length - NOTAS_NA_TELA).toLocaleString("pt-BR")}. Resolva estas primeiro.`)));
  if (!lista.children.length)
    lista.append(el("li", { class: "nota certa" }, el("p", null, "Nada para corrigir.")));

  // Quem resolveu uma nota pelo teclado continua na mesma altura da lista, em vez de voltar ao começo da página.
  if (focada !== undefined) (lista.children[Math.min(Number(focada) + faltando.length, lista.children.length - 1)]?.querySelector("button") ?? achar("titulo")).focus();
}
