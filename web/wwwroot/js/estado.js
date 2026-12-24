// A planilha aberta e o que a pessoa já mudou nela. Só dados: não mexe na tela, então dá para testar no Node.

/** Uma correção é uma lista de trocas { linha, celula, antes, depois }. Linha 0 é o cabeçalho. */
export class Planilha {
  constructor(tabela, modelo) {
    this.modelo = modelo;
    this.cabecalho = [...tabela.cabecalho];
    this.linhas = tabela.linhas.map((l) => ({ numero: l.numero, celulas: [...l.celulas] }));
    this.porNumero = new Map(this.linhas.map((l) => [l.numero, l]));
    this.feitas = [];
    this.aceitas = new Set(); // dúvidas em que a pessoa disse "está certo"
  }

  #celulas(linha) { return linha === 0 ? this.cabecalho : this.porNumero.get(linha).celulas; }

  valor(linha, celula) { return this.#celulas(linha)[celula] ?? ""; }

  /** Faz todas as trocas de uma vez, e um só desfazer volta todas. Devolve se algo mudou. */
  corrigir(trocas) {
    const reais = trocas
      .map((t) => ({ ...t, antes: this.valor(t.linha, t.celula) }))
      .filter((t) => t.antes !== t.depois);
    for (const t of reais) this.#celulas(t.linha)[t.celula] = t.depois;
    if (reais.length) this.feitas.push(reais);
    return reais.length > 0;
  }

  desfazer() {
    const trocas = this.feitas.pop() ?? [];
    for (const t of trocas.toReversed()) this.#celulas(t.linha)[t.celula] = t.antes;
    return trocas;
  }

  mudada(linha, celula) { return this.feitas.some((ts) => ts.some((t) => t.linha === linha && t.celula === celula)); }

  // A dúvida aceita vale para aquele texto. Se a célula mudar, a pergunta volta.
  #chave(a) { return `${a.linha} ${a.celula} ${this.valor(a.linha, a.celula)}`; }
  aceitar(achado) { this.aceitas.add(this.#chave(achado)); }
  semAceitas(achados) { return achados.filter((a) => a.gravidade === "erro" || !this.aceitas.has(this.#chave(a))); }

  pedido() { return { modelo: this.modelo, cabecalho: this.cabecalho, linhas: this.linhas }; }
}

/** As sugestões de erro que dá para aceitar de uma vez. Dúvida fica de fora: essa a pessoa decide uma por uma. */
export const consertosSeguros = (achados) => achados
  .filter((a) => a.gravidade === "erro" && a.sugestao)
  .map((a) => ({ linha: a.linha, celula: a.celula, depois: a.sugestao }));
