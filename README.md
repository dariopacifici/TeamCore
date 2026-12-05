# TeamCore — Portale Gestionale Polisportiva
Applicazione generica per la gestione di polisportive e associazioni sportive dilettantistiche (dati di esempio inclusi).  
**Sezione di esempio:** **Pallavolo (Volley)** — Under 13, Under 16 Femminile, Prima Divisione, Serie D Femminile  
**Stack Tecnologico:** .NET Core 10 (`net10.0`) + SQLite (`teamcore.db`) + Bootstrap 5

---

## 🚀 Avvio Rapido & Debug con F5 in VSCode

1. In **VSCode**, premi semplicemente **F5** (oppure apri la scheda **Esegui e debug** e avvia `TeamCore (.NET Core Web - F5 Debug)`).
2. L'applicazione si compila in automatico, collega il debugger e apre il browser all'indirizzo:
   ```
   http://localhost:5005
   ```
3. Il database SQLite (`teamcore.db`) si autoconfigura e si popola automaticamente al primo avvio.

---

## 👥 Credenziali di Accesso e 5 Profili RBAC

Al primo avvio vengono creati gli account di test. La password comune è quella della variabile d'ambiente `TEAMCORE_SEED_PASSWORD`; se non è impostata viene generata a caso e mostrata una sola volta nella console.
```
TEAMCORE_SEED_PASSWORD="UnaPasswordRobusta!" dotnet run
```

Nella pagina di login (`/Account/Login`) in ambiente di sviluppo è presente una **barra rapida a 1-click** con 5 pulsanti per entrare immediatamente con qualunque profilo:

| N. | Profilo RBAC | Utente di Test | Email | Funzionalità Principali |
|---|---|---|---|---|
| **1** | **Admin (Amministratore)** | Marco Rossi | `admin@example.com` | Controllo totale, configurazione stagioni sportive, gestione utenti e ruoli RBAC, audit log immutabili di sicurezza. |
| **2** | **Direttore Sportivo** | Luca Bianchini | `dir.sportivo@example.com` | Anagrafica squadre (Volley), calendario gare/allenamenti, monitoraggio convocazioni e registro presenze. |
| **3** | **Tesoriere** | Francesca Verdi | `tesoreria@example.com` | Gestione economica quote, verifica e validazione bonifici con ricevute progressive detraibili 730, gestione catalogo materiale e ordini magazzino. |
| **4** | **Allenatore (Coach)** | Coach Andrea Neri | `coach.neri@example.com` | Convocazioni per le partite con RSVP, registro presenze allenamenti, bacheca di squadra riservata, visualizzazione taglie kit e stato quote atleti (sola lettura economica). |
| **5a** | **Genitore (Minori)** | Roberto Gialli | `genitore.gialli@email.com` | Vista a carico del figlio *Simone Gialli* (Under 13 Volley): conferma convocazioni RSVP, pagamento quote/rate con Carta, PayPal, PagoPA o bonifico bancario, ordine materiale sportivo dalla vetrina. |
| **5b** | **Atleta Maggiorenne** | Giorgia Conti | `giorgia.conti@email.com` | Atleta autonoma (Serie D Femminile Volley): gestione tesseramento, scadenze visite mediche, pagamenti quote e calendario gare. |

---

## 🛠️ Anagrafiche di Sistema & Funzionalità CRUD

Tutte le voci del sistema sono ora **completamente modificabili e cancellabili**:

1. **🏃 Anagrafica Atleti (`/Athletes`):**
   - **Nuovo Atleta:** Inserimento anagrafico rapido o tramite wizard tesseramento in 4 step.
   - **Modifica:** Aggiornamento di tutti i campi (nome, cognome, data nascita, codice fiscale, sesso, visita medica, taglia kit, note).
   - **Cancellazione Protetta con DOPPIA CONFERMA:** Per evitare cancellazioni accidentali, il modale richiede esplicitamente di digitare il cognome dell'atleta prima di sbloccare l'eliminazione definitiva di tesseramenti, convocazioni e presenze collegate.
2. **🏢 Anagrafica Impianti Sportivi (`/Settings`):**
   - Palazzetto dello Sport e Palestra Comunale Valle Martella.
   - **Inserimento, Modifica e Cancellazione con DOPPIA CONFERMA:** Richiede la digitazione del nome dell'impianto prima dell'eliminazione definitiva.
3. **🏐 Anagrafica Squadre & Tariffe (`/Teams`):**
   - Creazione nuova squadra, modifica categoria, allenatore assegnato, quota annuale e numero di rate.
   - Controllo di sicurezza: non è possibile eliminare una squadra con atleti attivi.
4. **🏷️ Anagrafica Materiali & Magazzino (`/Shop`):**
   - Creazione nuovi articoli da catalogo (nome, categoria, prezzo in euro, descrizione, immagine).
   - Modifica prezzi e caratteristiche.
   - Gestione delle taglie e giacenze di magazzino in tempo reale.
   - Cancellazione articoli dal catalogo.
5. **💰 Anagrafica Quote & Addebiti (`/Payments`):**
   - Creazione quote personalizzate per atleta.
   - Modifica causale, importo, data di scadenza, stato del pagamento e numero di ricevuta fiscale.
   - Cancellazione quote.
6. **📅 Calendario & Gare (`/Calendar`):**
   - Programmazione partite di campionato FIPAV, amichevoli e allenamenti.
   - Modifica orari, avversari e impianti.
   - Cancellazione eventi.
