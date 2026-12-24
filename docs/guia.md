# Guia de estudo: Confere

Este guia é para entender o projeto e conseguir explicar cada parte dele.

## 1. Como abrir

1. No Rider, abra o arquivo `Confere.slnx`.
2. Escolha `Confere` ao lado do botão verde e clique nele.
3. O site fica em http://localhost:5085. Não precisa de banco de dados.

## 2. O caminho de uma planilha

```text
arquivo → Codificacao → LeitorDeCsv → Conferencia → Relatorios → tela
          bytes viram    texto vira     cada célula    soma as
          texto          tabela         ganha nota     linhas certas
```

O servidor não guarda nada. Depois de ler o arquivo, a tabela fica no navegador. A cada correção, a tela manda a tabela inteira de volta e recebe os erros de novo. É mais simples do que guardar a planilha no servidor, e ninguém deixa CPF de cliente em um banco sem querer.

## 3. De onde veio cada ideia

| Exercício | O que virou aqui |
| --- | --- |
| Vendas de carros em CSV, com menu de relatórios | Modelo `Vendas` e `Relatorios.cs` |
| Exportar alunos para CSV | Modelo `Alunos`, com os mesmos nomes de coluna |
| Hotel: dias vezes o valor do quarto | Modelo `Hotel`, mais a regra do quarto ocupado |
| Pizzaria | Modelo `Pizzaria` |

## 4. Por onde começar a ler

1. `web/Leitura/Valores.cs`: funções pequenas, uma por tipo de valor. Leia junto com `testes/ValoresTestes.cs`.
2. `web/Modelos/ModeloDePlanilha.cs` e `Modelos.cs`: o que cada planilha tem de diferente.
3. `web/Servicos/Conferencia.cs`: o método `Rodar` é o coração do projeto.
4. `web/Servicos/Relatorios.cs`: LINQ com `GroupBy` e `Sum`.
5. `web/Controllers/PlanilhasController.cs`: os endereços da API.
6. `web/wwwroot/js/inicio.js`: como a tela junta tudo.

Deixe `web/Leitura/LeitorDeCsv.cs` por último. É a parte mais difícil.

## 5. As ideias que importam

**Por que não usar `Split(';')`.** Em `108;"Silva; Filhos";89000`, o `Split` acha quatro pedaços, e são três. O leitor anda letra por letra e lembra se está dentro ou fora das aspas. Isso se chama máquina de estados.

**Acentos.** O mesmo "ã" é gravado de um jeito em UTF-8 e de outro no Excel antigo. `Codificacao.cs` tenta UTF-8 no modo rigoroso. Se der erro, é o antigo.

**"75.000" é quanto?** No Brasil, setenta e cinco mil. Nos Estados Unidos, setenta e cinco. A regra está em `Valores.Numero`: ponto seguido de grupos de três é milhar.

**CPF.** Os dois últimos números saem de uma conta com os nove primeiros. Por isso dá para saber que um CPF está errado sem consultar ninguém. Isso não prova que ele é de alguém.

**Erro ou dúvida.** Erro é certeza, e tira a linha do relatório. Dúvida é palpite, e só pede uma olhada. "Aceitar sugestões" nunca mexe nas dúvidas.

**Distância de Levenshtein.** Quantas letras é preciso trocar, pôr ou tirar para um nome virar o outro. "Perera" e "Pereira" têm distância 1. Está em `Textos.Distancia`.

**Mediana, e não média.** Para achar um preço absurdo, comparo com o valor do meio. Um preço de um milhão puxa a média para cima e se esconde. A mediana quase não muda.

**Quarto ocupado.** Comparar todas as reservas com todas seria lento. Pondo as do mesmo quarto em ordem de entrada, basta comparar cada uma com a que sai mais tarde entre as anteriores. O teste `Conflito_de_quarto_bate_com_a_conta_mais_simples` sorteia 300 hotéis e confere as duas contas.

**Fórmula em planilha é perigosa.** Uma célula com `=HYPERLINK(...)` pode mandar dados para outro site quando alguém abre o arquivo. Ao baixar, o Confere põe um apóstrofo na frente.

**Nada de HTML vindo da planilha.** `dom.js` cria os elementos e põe o conteúdo como texto. Se uma célula tiver `<script>`, ela aparece escrita na tela e não roda.

## 6. Exercícios

Faça na ordem. Cada um é um commit.

1. **Fácil:** no modelo `Pizzaria`, faça a coluna `Sabor` aceitar também o nome "Recheio". Teste mudando o nome da coluna na tela.
2. **Médio:** faça `Valores.Data` entender "5 de março de 2026". Comece escrevendo o teste.
3. **Difícil:** crie o modelo `Livros` (código, título, autor, retirada e devolução). A devolução não pode ser antes da retirada. Só `Modelos.cs` muda, e você precisa de um `web/wwwroot/exemplos/livros.csv`.

## 7. Perguntas que podem aparecer na entrevista

**Por que não usou uma biblioteca de CSV?** Para aprender como funciona. Em uma empresa eu usaria a CsvHelper, que já foi testada por muita gente.

**Onde estão os dados?** Em lugar nenhum do servidor. O arquivo é lido na memória e esquecido.

**E se duas pessoas usarem ao mesmo tempo?** Cada pedido leva a própria tabela, então uma não vê a da outra. Se muita gente mandar planilha junto, algumas esperam em uma fila (`AddConcurrencyLimiter`, em `Program.cs`).

**E se a pessoa corrigir duas células bem rápido?** A resposta da primeira pode chegar depois da segunda. `inicio.js` cancela o pedido antigo com `AbortController`, e só a última resposta vale.

**Como você sabe que o leitor de CSV está certo?** Além dos casos escritos à mão, um teste sorteia 500 tabelas com aspas, quebras de linha e emojis, grava, lê de volta e compara.

**Você fez sozinho?** Diga a verdade: foi feito com a ajuda do Claude, a partir de ideias dos seus exercícios. Depois explique uma parte que você entende bem.
