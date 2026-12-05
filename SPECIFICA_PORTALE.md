# Specifiche di Progetto: Portale Gestionale per Società e Associazioni Sportive
**Tecnologia Stack (Derivata da "Commercialista Facile"):** netcore 10 + sqlite + bootstrap

---

## 1. Architettura dei Ruoli e Profili (RBAC)
Il sistema gestisce 5 profili principali con permessi differenziati:

1. **Admin (Amministratore Generale):**
   * Controllo totale del sistema, configurazione stagioni sportive, gestione utenti e assegnazione ruoli.
   * Accesso ai log di audit e configurazione delle impostazioni generali della polisportiva.
2. **Direttore Sportivo:**
   * Gestione delle squadre, delle categorie (es. Under 16, Prima Squadra), dei calendari di allenamento e partite.
   * Supervisione delle comunicazioni tra allenatori e atleti/genitori.
   * Monitoraggio delle convocazioni e delle presenze.
3. **Tesoriere:**
   * Gestione economica e finanziaria dell'associazione.
   * Controllo incassi quote associative (maggiorenni e minorenni), gestione scadenze, solleciti di pagamento automatizzati.
   * Gestione ordini e pagamenti del materiale sportivo tramite la vetrina interna.
4. **Allenatori (Coach):**
   * Gestione della propria squadra o delle proprie categorie.
   * Inserimento presenze agli allenamenti, convocazioni per le partite, invio comunicazioni dirette e bacheca di squadra.
   * Visualizzazione dello stato dei pagamenti e delle taglie materiale dei propri atleti (sola lettura economica).
5. **Genitori / Atleti:**
   * *Atleta Maggiorenne:* Accesso autonomo alla propria area (pagamenti quote, scelta taglie materiale in vetrina, bacheca, calendario).
   * *Genitore (per figli minorenni):* Vista speculare e totale dei dati del/i figlio/i a carico (gestione pagamenti, autorizzazioni, scelta taglie, calendario e comunicazioni dedicate).

---

## 2. Moduli Funzionali Principali

### A. Gestione Pagamenti e Quote Associative
* **Quote Differenziate:** Gestione automatica o manuale delle quote per categoria (agonistico, promozionale, junior), sconti famiglia (secondo figlio) e rateizzazioni.
* **Stato Pagamenti:** Dashboard con evidenza di pagamenti saldati, in scadenza o insoluti.
* **Integrazione Gateway:** Possibilità di pagamento online (Stripe/PayPal/PagoPA) o caricamento ricevuta bonifico bancario con validazione del tesoriere.

### B. Vetrina Materiale Sportivo & Magazzino
* **Catalogo Articoli:** Gestione di divise, borse, tute di rappresentanza, magliette e gadget con gestione delle **taglie** (es. XS, S, M, L, XL, 2XL o taglie numeriche giovanili).
* **Momenti d'Acquisto Dedicati:**
  1. *Fase d'iscrizione / rinnovo:* Passaggio obbligato o consigliato nel flusso di tesseramento.
  2. *Sostituzione per usura/danneggiamento:* Richiesta straordinaria direttamente dal portale utente.
* **Logistica:** Aggiornamento automatico delle giacenze di magazzino e notifiche al magazziniere/tesoriere per la consegna.

### C. Bacheca Comune e Comunicazioni
* **Bacheca Centrale:** Annunci societari generali (es. eventi, tornei, chiusura impianti, sponsor).
* **Bacheca di Squadra:** Spazio dedicato per ogni categoria gestito dagli allenatori.
* **Sistema di Notifiche:** Invio di comunicazioni via email, notifiche push o SMS per promemoria scadenze, variazioni orari allenamenti o convocazioni.

### D. Calendari e Convocazioni
* **Calendario Unificato:** Vista filtrabile per impianto, squadra, tipo evento (Partita di campionato, Amichevole, Allenamento).
* **Gestione Convocazioni:** L'allenatore convoca la squadra; l'atleta (o il genitore) conferma la presenza in tempo reale.

---

## 3. Dati di Esempio (Setup per Polisportiva Esempio)

### Anagrafica Società & Sezioni Sportive
* **Nome Associazione:** Polisportiva Esempio S.S.D.
* **Sede Principale:** Palazzetto dello Sport, Viale dello Sport 1, 00000 Città di esempio
* **Sezioni Attive:** 
  * Pallavolo (Under 13, Under 16 Femminile, Prima Divisione)

### Utenti di Esempio (Seed Data)
1. **Admin:** 
   * Nome: *Marco Rossi* (admin@example.com)
2. **Direttore Sportivo:** 
   * Nome: *Luca Bianchini* (dir.sportivo@example.com)
3. **Tesoriere:** 
   * Nome: *Francesca Verdi* (tesoreria@example.com)
4. **Allenatore:** 
   * Nome: *Coach Andrea Neri* (basket.under18@example.com)
5. **Genitore (di minore):** 
   * Nome: *Roberto Gialli* (genitore.gialli@email.com) -> *Figlio Atleta:* *Simone Gialli* (Under 14 Basket)
6. **Atleta Maggiorenne:** 
   * Nome: *Giorgia Conti* (giorgia.conti@email.com - Serie D Volley)

### Catalogo Vetrina Materiale (Esempio)
* **Kit Gara Ufficiale (Maglia + Pantaloncino):** € 45,00 (Taglie: 6-8 anni, 10-12 anni, S, M, L, XL)
* **Borsa Sportiva Ufficiale con Logo:** € 30,00 (Taglia Unica)
* **Felpa di Rappresentanza:** € 35,00 (Taglie: S, M, L, XL)
* **T-shirt Allenamento Tecnica:** € 18,00 (Taglie: XS, S, M, L, XL)

---

## 4. Flusso Utente Tipo (User Journey)
1. **Accesso / Registrazione:** Il nuovo utente si registra specificando se è un atleta maggiorenne o un genitore di un minore.
2. **Compilazione Profilo & Tesseramento:** Inserimento dati anagrafici, certificato medico (con controllo scadenza) e scelta della taglia del materiale di base.
3. **Scelta Vetrina:** Selezione di eventuali elementi extra dal catalogo.
4. **Checkout & Pagamento:** Riepilogo quota associativa + materiale, scelta modalità di pagamento e generazione ricevuta contabile gestita dall'area tesoreria.
5. **Operatività Quotidiana:** Accesso alla bacheca, visualizzazione allenamenti e conferma presenze alle partite.
