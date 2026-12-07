# 🎓 Examensarbete: arbetsplan och mål

Detta är arbetsplanen och målet för mitt examensarbete, **Vaultline**, som ligger i [ARBETSPLAN.md](ARBETSPLAN.md) i projektets repo. Samma innehåll finns som PDF: [work/teacher/arbetsplan.pdf](work/teacher/arbetsplan.pdf).

> **Senast uppdaterad:** 2026-12-07 · **Gren:** `pre-alpha` · **Fas:** planering (före vecka 1)
> **Utbildning:** Mjukvaruutvecklare .NET (fullstack) · **Repo:** https://github.com/CodTanium/ExamensArbete
> **Status:** ✅ klart · 🟡 pågår · ⬜ ej påbörjat

> [!IMPORTANT]
> **Denna plan är inte slutgiltig.** Verktyg, språk och annat kan ändras beroende på omständigheterna!

---

## 🎯 Mål
Jag ska bygga **Vaultline**, en webbplattform som flera organisationer (tenants) kan dela säkert. **Varje organisation ser bara sin egen data.**

Projektet visar att jag kan designa, bygga, testa och driftsätta ett komplett fullstack-system på samma sätt som man gör i riktiga företag.

## 📋 Översikt
| Del | Innehåll | Status |
|---|---|---|
| Arkitektur | Modulär monolit, 10 arkitekturbeslut ([docs/adr/](docs/adr/README.md)) | ✅ |
| Design | Designöversikt ([docs/design-overview.md](docs/design-overview.md)) | ✅ |
| CI/CD | GitHub Actions: build, test, säkerhetsskanning, release ([.github/workflows/](.github/workflows/)) | 🟡 |
| Kod | Backend, frontend, tester | ⬜ |

## 🛠️ Teknik
| Område | Val |
|---|---|
| **Backend** | ASP.NET Core (.NET 10), EF Core, SQL Server |
| **Frontend** | React med TypeScript (Vite) |
| **Arkitektur** | Modulär monolit med dokumenterade arkitekturbeslut (ADR) |
| **Kvalitet** | Enhetstester, integrationstester, Playwright end-to-end, CI med GitHub Actions, Docker |
| **Extra** | Stripe (testläge) för prenumerationer, AI-kunskapsassistent som bara svarar utifrån organisationens egna dokument |

## 🏗️ Arkitektur i korthet
```mermaid
flowchart LR
    Web[React + TypeScript] --> Api[ASP.NET Core API<br/>TenantContext + moduler]
    Api --> Sql[(SQL Server)]
    Api --> Blob[(Fillagring)]
    Api --> Worker[Bakgrundsjobb]
    Api --> Ext[Stripe / AI]
```

## 🗓️ Arbetsplan (20 veckor)
```mermaid
timeline
    title Vaultline – 20 veckor
    Vecka 1–2   : Förstudie och grund
    Vecka 3–5   : Identitet och multi-tenancy
    Vecka 6–9   : Kärnflöden
    Vecka 10–12 : Dokument och integrationer
    Vecka 13–14 : Prenumerationer
    Vecka 15–17 : AI-assistent
    Vecka 18–20 : Härdning och presentation
```

| Vecka | Fas | Resultat | Status |
|---|---|---|---|
| 1–2 | Förstudie och grund | Krav, arkitektur, lösningsskelett, Docker, CI | 🟡 |
| 3–5 | Identitet och multi-tenancy | Inloggning, organisationer, roller, dataisolering med tester | ⬜ |
| 6–9 | Kärnflöden | Arbetsytor, uppgifter, statusflöde, React-vyer, aktivitetshistorik | ⬜ |
| 10–12 | Dokument och integrationer | Säker filuppladdning, bakgrundsjobb, en extern integration | ⬜ |
| 13–14 | Prenumerationer | Planer och gränser, Stripe-betalning och webhooks | ⬜ |
| 15–17 | AI-assistent | Dokumentsökning med källhänvisningar, avgränsad per organisation | ⬜ |
| 18–20 | Härdning och presentation | Säkerhetstestrapport, övervakning, driftsättning i Azure, demo | ⬜ |

## ✅ Klart när
Alla **16 acceptanskriterier** är bevisade med ett test eller ett demosteg.

Det viktigaste kriteriet: **organisation A kan aldrig se organisation B:s data**, inte heller via AI-assistenten.

## 📦 Leverans
- [ ] Källkod på GitHub
- [ ] Arkitektur- och databasdiagram
- [ ] API-dokumentation
- [ ] Testrapport för dataisolering
- [ ] Livedemo
- [ ] Presentation

## 🔗 Mer att läsa
| Dokument | Vad |
|---|---|
| [README.md](README.md) | Projektsidan (engelska) |
| [docs/design-overview.md](docs/design-overview.md) | Designöversikt |
| [docs/adr/](docs/adr/README.md) | Arkitekturbeslut (ADR-001 till ADR-010) |
| [work/PLAN.md](work/PLAN.md) | Detaljerad plan med alla delsteg |
| [docs/test-matrix.md](docs/test-matrix.md) | Testmatris |
