// Rode com: node --test testes/estado.test.mjs
import { test } from "node:test";
import assert from "node:assert/strict";
import { Planilha, consertosSeguros } from "../web/wwwroot/js/estado.js";

const nova = () => new Planilha({ cabecalho: ["Venda", "Vendedor"], linhas: [{ numero: 2, celulas: ["1", "Ana"] }, { numero: 5, celulas: ["2", "Bia"] }] }, "vendas");

test("um desfazer volta todas as trocas feitas juntas", () => {
  const p = nova();
  assert.equal(p.corrigir([{ linha: 2, celula: 1, depois: "Eva" }, { linha: 5, celula: 0, depois: "9" }]), true);
  assert.deepEqual([p.valor(2, 1), p.valor(5, 0)], ["Eva", "9"]);
  p.desfazer();
  assert.deepEqual([p.valor(2, 1), p.valor(5, 0), p.feitas.length], ["Ana", "2", 0]);
});

test("duas trocas na mesma célula voltam ao valor do começo", () => {
  const p = nova();
  p.corrigir([{ linha: 2, celula: 1, depois: "x" }, { linha: 2, celula: 1, depois: "y" }]);
  p.desfazer();
  assert.equal(p.valor(2, 1), "Ana");
});

test("escrever a mesma coisa não conta como mudança", () => {
  const p = nova();
  assert.equal(p.corrigir([{ linha: 2, celula: 1, depois: "Ana" }]), false);
  assert.deepEqual(p.desfazer(), []);
});

test("o nome da coluna também pode ser corrigido", () => {
  const p = nova();
  p.corrigir([{ linha: 0, celula: 1, depois: "Quem vendeu" }]);
  assert.deepEqual(p.pedido().cabecalho, ["Venda", "Quem vendeu"]);
});

test("dúvida aceita some, e volta se a célula mudar", () => {
  const p = nova();
  const duvida = { linha: 2, celula: 1, gravidade: "duvida" };
  p.aceitar(duvida);
  assert.deepEqual(p.semAceitas([duvida]), []);
  p.corrigir([{ linha: 2, celula: 1, depois: "Anna" }]);
  assert.deepEqual(p.semAceitas([duvida]), [duvida]);
});

test("aceitar todas as sugestões não mexe nas dúvidas", () => {
  const achados = [
    { linha: 2, celula: 0, gravidade: "erro", sugestao: "7" },
    { linha: 2, celula: 1, gravidade: "duvida", sugestao: "Bia" },
    { linha: 5, celula: 0, gravidade: "erro", sugestao: null },
  ];
  assert.deepEqual(consertosSeguros(achados), [{ linha: 2, celula: 0, depois: "7" }]);
});
