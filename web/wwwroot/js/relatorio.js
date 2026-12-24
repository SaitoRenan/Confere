// O relatório das linhas certas: os números, o gráfico por mês e as somas por grupo. As barras são CSS, com o valor escrito.
import { achar, contar, el } from "./dom.js";

const reais = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const curto = new Intl.NumberFormat("pt-BR", { notation: "compact", maximumFractionDigits: 1 }); // 204.900 vira "204,9 mil"
const inteiro = new Intl.NumberFormat("pt-BR");
const mesCurto = new Intl.DateTimeFormat("pt-BR", { month: "short", timeZone: "UTC" });

/** "2026-03" vira "mar.", e o primeiro de cada ano leva o ano junto. */
export const nomeDoMes = (texto, i) => {
  const mes = mesCurto.format(new Date(`${texto}-01T00:00:00Z`)).replace(".", "");
  return i === 0 || texto.endsWith("-01") ? `${mes} ${texto.slice(0, 4)}` : mes;
};

const escrever = (n) => (n.tipo === "dinheiro" ? reais : inteiro).format(n.valor);

export function mostrar(relatorio, modelo, linhasComErro) {
  const casa = achar("relatorio");
  if (!relatorio) {
    casa.replaceChildren(el("h2", { id: "titulo-relatorio" }, "Relatório"),
      el("p", null, "O relatório aparece quando pelo menos uma linha estiver certa."));
    return;
  }
  const titulo = (nome) => `Por ${nome}${relatorio.emDinheiro ? ", em reais" : ""}`;
  const palavra = modelo.id === "alunos" ? ["aluno", "alunos"] : ["linha", "linhas"];

  const barras = (fatias, classe, nome) => {
    const maior = Math.max(...fatias.map((f) => f.valor), 1);
    return el("ul", { class: classe }, fatias.map((f, i) => el("li", { "--parte": f.valor / maior },
      el("span", { class: "nome" }, nome(f.nome, i)),
      el("span", { class: "barra", "aria-hidden": "true" }),
      el("span", { class: "valor" }, relatorio.emDinheiro ? curto.format(f.valor) : contar(f.linhas, ...palavra)))));
  };

  casa.replaceChildren(
    el("div", { class: "titulo-do-relatorio" },
      el("h2", { id: "titulo-relatorio" }, "O que a planilha conta"),
      linhasComErro > 0 && el("p", null, `Só com as linhas certas. ${contar(linhasComErro, "linha com erro ficou", "linhas com erro ficaram")} de fora.`)),
    el("dl", { class: "numeros" }, relatorio.numeros.map((n) => el("div", null, el("dt", null, n.nome), el("dd", null, escrever(n))))),
    el("div", { class: "graficos" },
      relatorio.meses.length > 1 && el("section", { class: "por-mes" }, el("h3", null, titulo("mês")),
        barras(relatorio.meses, relatorio.meses.length > 12 ? "barras" : "colunas", nomeDoMes)),
      relatorio.grupos.map((g) => el("section", null, el("h3", null, titulo(g.nome.toLowerCase())), barras(g.fatias, "barras", (n) => n)))));
}
