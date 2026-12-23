---
title: Antall kombinasjoner
objective: Du lærer å finne hvor mange måter du kan velge på, uten å skrive opp alle.
---

## Én av hvert slag {#two}

Du har 4 gensere og 3 bukser, og skal velge én genser og én bukse. Hver genser kan du bruke sammen med alle de 3 buksene. Rutenettet viser alle måtene. Hver rute er én genser sammen med én bukse:

:::visual{type="combinations" a="4" b="3" c="1"}
:::

$$4 \cdot 3 = 12$$

Du kan velge på 12 måter. Du ganger altså antallet av det ene slaget med antallet av det andre.

## Tre slag {#three}

Har du 2 luer også, kan hver av de 12 måtene brukes med begge luene. Da får du ett rutenett for hver lue:

:::visual{type="combinations" a="4" b="3" c="2"}
:::

$$12 \cdot 2 = 24$$

Du kan også gange alle tallene med en gang:

$$4 \cdot 3 \cdot 2 = 24$$

## Spiller rekkefølgen noen rolle? {#order}

Nei. Tar du på deg genseren først eller buksen først, har du likevel på deg de samme klærne. Derfor teller du hver måte bare én gang.

## Vanlige feil {#slip}

- Du legger sammen, som $4 + 3 = 7$. Da teller du plaggene, ikke måtene å velge på.
- Du glemmer ett av slagene når det er tre.
- Du ganger to av tallene, men legger til det tredje.

## Prøv selv {#try}

- Du har 5 gensere og 2 bukser. På hvor mange måter kan du velge én av hver?
- En kafé har 6 slags is og 7 slags saus. På hvor mange måter kan du velge én is og én saus?
- Du har 3 gensere, 3 bukser og 4 luer. På hvor mange måter kan du velge én av hver?

## Øv {#practice}

Se for deg rutenettet før du regner.

:::practice{definition="statistics.counting-combinations.combinations-small" version="1"}
:::

:::practice{definition="statistics.counting-combinations.combinations-medium" version="1"}
:::

:::practice{definition="statistics.counting-combinations.combinations-large" version="1"}
:::
