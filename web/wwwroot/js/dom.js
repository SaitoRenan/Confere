// Cria elementos sem escrever HTML em texto: o que vem da planilha entra sempre como letra, nunca como código.

export function el(nome, atributos, ...filhos) {
  const no = document.createElement(nome);
  for (const [chave, valor] of Object.entries(atributos ?? {})) {
    if (valor === null || valor === undefined || valor === false) continue;
    if (chave.startsWith("on")) no.addEventListener(chave.slice(2), valor);
    else if (chave.startsWith("--")) no.style.setProperty(chave, valor); // a CSP não deixa escrever no atributo style
    else if (chave === "value") no.value = valor;
    else no.setAttribute(chave, valor === true ? "" : valor);
  }
  no.append(...filhos.flat(Infinity).filter((f) => f !== null && f !== undefined && f !== false));
  return no;
}

export const achar = (id) => document.getElementById(id);
export const contar = (n, um, varios) => `${n.toLocaleString("pt-BR")} ${n === 1 ? um : varios}`;
