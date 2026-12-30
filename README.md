# Isola

L'isola dinamica dell'iPhone, per **Windows 11**: una linguetta nera attaccata al bordo alto dello schermo, che si allarga quando succede qualcosa.

> **Arrivi da TikTok?** Apri questa pagina dal PC: dal telefono non si installa.

![L'isola aperta sulla musica, con il calendario a destra](docs/musica.png)

| Chiusa, con musica e Claude al lavoro | Timer |
| --- | --- |
| ![Isola chiusa](docs/chiusa.png) | ![Timer](docs/timer.png) |

Le immagini usano dati di esempio.

## Che cosa mostra

- **Musica** di Spotify, con copertina, comandi e onde che seguono il suono. YouTube e gli altri programmi si aggiungono dal menu.
- **Claude Code e Codex:** chi lavora, chi ha finito, chi aspetta una risposta.
- **Notifiche** delle app, volume, cuffie, chiavette, microfono e webcam in uso.
- **Timer** e **calendario** di iPhone, Google o Outlook, con un avviso prima degli impegni.

## Installazione

Serve Windows 11 a 64 bit. Non servono altri programmi né i permessi di amministratore.

1. **Code**, **Download ZIP**, poi **Estrai tutto**.
2. Doppio clic su `Installa Isola.cmd`. Il programma viene compilato sul tuo PC con il compilatore già presente in Windows.
3. Se Windows chiede il permesso di leggere le notifiche, rispondi sì.

Se Windows mostra un avviso prima di partire, è perché il programma non ha una firma a pagamento: scegli **Ulteriori informazioni**, poi **Esegui comunque**.

Per aggiornarla ripeti gli stessi passi. Per toglierla: `Togli Isola.cmd`.

## Come si usa

- **Clic:** si apre. **Rotella:** volume. **Tasto destro:** tutte le opzioni.
- Sopra una finestra diventa una linea sottile: per farla crescere ferma il mouse in cima allo schermo, al centro.
- A schermo intero sparisce. Con un film o un sito le notifiche escono lo stesso; con un gioco solo gli avvisi importanti.

La guida completa è in [LEGGIMI.txt](LEGGIMI.txt).

## Grandezza

Si adatta da sola ai pollici e alla risoluzione del monitor. Se la vuoi diversa: tasto destro, **Grandezza**, dal 70 al 150%.

## Che cosa cambia sul PC

- Mentre è accesa spegne i riquadri di notifica di Windows in basso a destra. I messaggi restano nel centro notifiche e i riquadri tornano quando la chiudi.
- Crea l'attività pianificata «Isola», per partire all'accesso a Windows.
- Se c'è Claude Code, aggiunge nove voci `hooks` a `.claude\settings.json`, dopo averne salvato una copia.

`Togli Isola.cmd` annulla tutto questo.

## Privacy

Non invia i tuoi dati a nessuno. Va in rete solo per leggere i calendari che colleghi; i loro link restano sul PC, cifrati da Windows. I messaggi non vengono salvati.

## Limiti

- L'effetto vetro non funziona su un monitor ruotato. Mentre si vede, l'isola non compare negli screenshot: si spegne dal menu.
- È provata su un solo PC. Se qualcosa non va, `%LOCALAPPDATA%\Isola\diario.txt` contiene note tecniche utili.

## Altri progetti

Video e novità su TikTok: [@sono.pico](https://www.tiktok.com/@sono.pico). Se Isola ti piace, lascia una stella ⭐ e segui [sono-pico](https://github.com/sono-pico) su GitHub.

## Licenza

[MIT](LICENSE). Usa [SharpDX](https://github.com/sharpdx/SharpDX) 4.2, con la [sua licenza MIT](librerie/LICENZA-SharpDX.txt).

Progetto personale, non affiliato ad Apple, Spotify, Anthropic, OpenAI o Microsoft. I nomi appartengono ai rispettivi proprietari.
