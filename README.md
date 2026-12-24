# Confere

A web page that finds the mistakes in a spreadsheet. Drop a CSV file and it circles each wrong cell in red, says what is wrong, offers a fix when it can guess one, and builds a report with the correct rows. Built with C# and ASP.NET Core. The interface is in Portuguese.

![A car sales spreadsheet with eight mistakes circled in red and three doubts in yellow](docs/planilha.png)

| Report | On a phone |
| --- | --- |
| ![Report with revenue by month, brand and salesperson](docs/relatorio.png) | ![The same page on a phone](docs/celular.png) |

It grew out of school exercises that read and wrote CSV files: car sales, a pizzeria, hotel bookings and a student register. Each one became a template here.

## What it does

- **Reads real CSV files.** Cells in quotes with separators and line breaks inside, `;` `,` tab or `|`, and both UTF-8 and the old Windows encoding. The parser is written by hand, without a library.
- **Finds mistakes cell by cell.** Impossible dates (30 February), CPF numbers whose check digits don't match, repeated IDs, empty required cells, rows with too many cells.
- **Knows what Excel breaks.** It deletes the leading zero of a CPF and turns long numbers into `1,23457E+10`. The first gets a one-click fix, the second an explanation.
- **Checks rows against each other.** Two hotel bookings can't share a room on the same night.
- **Raises doubts, without blocking.** Is "Carlos Perera" the same person as "Carlos Pereira"? Does this price have an extra zero?
- **Lets you fix it right there.** Edit any cell, accept one suggestion or all of them, undo, and download the clean file.
- **Builds a report** from the correct rows only: totals, by month, by group.

Files are processed in memory and never stored. There is no database and no login.

## Tech stack

| Part | Technology |
| --- | --- |
| Back end | C#, .NET 10, ASP.NET Core Web API |
| Front end | HTML, CSS and JavaScript modules, no framework |
| Tests | xUnit for the rules and the whole API, `node:test` for the undo logic |
| Automation | GitHub Actions runs every test and checks the Docker image |

## Project structure

```text
web/
├── Leitura/       reads and writes CSV; turns text into dates, money and documents
├── Modelos/       the four templates: their columns and rules
├── Servicos/      checks the spreadsheet and builds the report
├── Controllers/   the API
└── wwwroot/       the page and the sample spreadsheets
testes/            automated tests
docs/              screenshots and the study guide (Portuguese)
```

Adding a template means adding one object to [`Modelos.cs`](web/Modelos/Modelos.cs) and one sample file. Nothing else changes.

## Run locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project web
```

Open http://localhost:5085. The page starts with a sample full of mistakes.

```bash
dotnet test testes
node --test testes/estado.test.mjs
```

Or with Docker:

```bash
docker build -t confere .
docker run -p 8080:8080 confere
```

## API

| Address | What it does |
| --- | --- |
| `GET /api/modelos` | Lists the templates |
| `POST /api/ler` | Receives the file, returns the table and the template it looks like |
| `POST /api/conferir` | Receives the table, returns the mistakes and the report |
| `POST /api/exportar` | Receives the table, returns a CSV with the correct rows |

## Limits

- CSV only. For an `.xlsx` file, it explains how to save it as CSV.
- Up to 2 MB, 5,000 rows and 40 columns.
- Finding similar names is a guess: it counts how many letters are different. That is why it is a doubt, not a mistake.
- When you download, cells that look like formulas get an apostrophe in front, so that Excel doesn't run them.

## About

The people, documents and numbers in the sample spreadsheets are invented. The code was written with the help of Claude, and [`docs/guia.md`](docs/guia.md) explains every part of it in Portuguese.

The Barlow font is under the [SIL Open Font License](web/wwwroot/fontes/LICENCA.txt).
