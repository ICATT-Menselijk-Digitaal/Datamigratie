# Selectielijsten en grondslag

Elke zaak in de e-Suite heeft een eigen grondslag: het selectielijstitem en het jaar van de selectielijst, bijvoorbeeld `6.1 2017 Ingewilligd`. De DMT zorgt dat een gemigreerde zaak in OpenZaak dezelfde grondslag krijgt.

## Hoe werkt de grondslag in OpenZaak?

In OpenZaak heeft een zaak geen eigen grondslag. De grondslag volgt uit de inrichting:

- Een **zaaktypeversie** hoort bij één selectielijstjaar (via het selectielijst-procestype).
- Een **resultaattype** van die versie verwijst naar een selectielijstklasse van dat jaar, bijvoorbeeld 6.1.
- Een zaak krijgt via zijn resultaat dus de selectielijstklasse van het resultaattype.

OpenZaak berekent de archiefnominatie en archiefactiedatum uit het resultaattype: de brondatum (bijvoorbeeld de einddatum) plus de archiefactietermijn van het resultaattype. Dat gebeurt opnieuw als de zaak wordt afgesloten, bijvoorbeeld na heropenen. Staat de zaak op de verkeerde versie of het verkeerde resultaattype, dan berekent OpenZaak een verkeerde datum. Daarom moet de grondslag kloppen, en is het niet genoeg om alleen de datum over te nemen.

## Inrichting in OpenZaak (functioneel beheer)

Dit doet functioneel beheer in OpenZaak, voordat er gemigreerd wordt:

1. Maak per zaaktype een versie voor **elk selectielijstjaar** dat in de e-Suite bij zaken van dat zaaktype voorkomt (bijvoorbeeld 2017 en 2020). Kies bij elke versie het selectielijst-procestype van dat jaar.
2. Laat de resultaattypen van elke versie verwijzen naar de **selectielijstklassen van hetzelfde jaar**, met hetzelfde nummer als in de e-Suite. Een e-Suite-zaak met `6.2.1 2017` heeft in de 2017-versie een resultaattype met klasse 6.2.1 nodig.
3. Controleer bij elk resultaattype de **archiefactietermijn** (hoe lang, bijvoorbeeld 5 jaar) en de **afleidingswijze** van de brondatum (vanaf wanneer, bijvoorbeeld "afgehandeld": de einddatum van de zaak). OpenZaak berekent de archiefactiedatum alleen met deze twee velden. De bewaartermijn die bij de selectielijstklasse hoort, gebruikt OpenZaak niet. Staat de klasse op 6.3 (1 jaar) maar de archiefactietermijn op 5 jaar, dan wordt de datum einddatum + 5 jaar.
4. Publiceer de versies. Conceptversies doen niet mee.

Heeft een zaaktype voor een jaar meerdere gepubliceerde versies, dan gebruikt de DMT alleen de versie met de **laatste datum begin geldigheid**. Dat geldt ook als die datum in de toekomst ligt en de versie nu nog niet geldig is: de DMT kijkt niet naar de datum van vandaag. Publiceer een versie met een toekomstige begin geldigheid dus pas als de zaken van dat jaar ermee gemigreerd mogen worden.

## Koppelen en mappen in de DMT

1. Koppel het e-Suite-zaaktype aan het OpenZaak-zaaktype. De lijst toont elk OpenZaak-zaaktype één keer, ook als het meerdere versies heeft.
2. De DMT toont per selectielijstjaar een tabblad, bijvoorbeeld **Selectielijst 2017** en **Selectielijst 2020**. Elk tabblad hoort bij de nieuwste versie van dat jaar, en toont de UUID, de versiedatum en het selectielijst-procestype van die versie.
3. Vul in **elk** tabblad alle mappings in. Een tabblad met een waarschuwingsicoon is nog niet compleet. De migratie kan pas starten als alle tabbladen compleet zijn.
4. Map het resultaat op het resultaattype waarvan de selectielijstklasse past bij de zaken van dat jaar. Een verkeerde resultaatmapping geeft per zaak een foutmelding (zie hieronder).

### Mappings kopiëren

Met **Mappings kopiëren van** bovenaan een tabblad neem je de mappings van een ander jaar over. De DMT zoekt in de doelversie het OpenZaak-type met **dezelfde omschrijving** (status, resultaattype, besluittype, documenttype, roltype en het informatieobjecttype voor de PDF). Vertrouwelijkheid en publicatieniveau worden één op één overgenomen.

- Mappings zonder match worden overgeslagen en onder de knop getoond. Vul die zelf in.
- Bestaande mappings van het doeljaar worden overschreven als er een match is. Mappings zonder match blijven staan.
- Heeft het doeljaar al mappings die door het kopiëren veranderen, dan toont de DMT vooraf welke mappings worden overschreven, met de huidige en de nieuwe waarde, en vraagt of je dat zeker weet.
- Wijzigingen in het tabblad die nog niet zijn opgeslagen, gaan bij het kopiëren verloren.
- Elk onderdeel (statussen, resultaattypen, ...) wordt apart gekopieerd. Mislukt een onderdeel, dan toont de DMT welk onderdeel; de andere onderdelen zijn wel gekopieerd. Kopieer opnieuw om het mislukte onderdeel alsnog over te nemen.
- Controleer na het kopiëren vooral de **resultaattypen**: de selectielijstklasse kan per jaar verschillen.

## Migreren per zaak

Voor elke zaak doet de DMT het volgende:

1. Hij leest het selectielijstitem van de zaak, bijvoorbeeld `6.1 2017 Ingewilligd`: het nummer (`6.1`, ook met meer niveaus zoals `6.2.1`) en het jaar (`2017`).
2. Hij kiest de zaaktypeversie van dat jaar en migreert de zaak met de mappings van dat tabblad.
3. Hij controleert de grondslag:
   - het domein van het nummer (`6`) is gelijk aan het procestype van de zaaktypeversie;
   - de zaak heeft een resultaat en dat resultaat is gemapt;
   - de selectielijstklasse van het gemapte resultaattype is **exact** gelijk aan het nummer (`6.1` = `6.1`).

Klopt een van deze punten niet, dan wordt de zaak niet gemigreerd. In de migratiegeschiedenis staat dan een melding met het selectielijstitem en het jaar. Bij een geslaagde zaak toont de migratiegeschiedenis het selectielijstjaar waarmee de zaak is gemigreerd.

### Foutmeldingen

| Situatie                                               | Wat te doen                                                                     |
| ------------------------------------------------------ | ------------------------------------------------------------------------------- |
| De zaak heeft geen selectielijstitem                   | Brondata in de e-Suite aanvullen                                                |
| Het item bevat geen nummer zoals 6.1, of geen jaar     | Brondata in de e-Suite controleren                                              |
| Het item bevat alleen een domein (6 in plaats van 6.1) | Brondata in de e-Suite controleren                                              |
| Het OpenZaak-zaaktype heeft geen versie voor het jaar  | Versie voor dat jaar aanmaken in OpenZaak en opnieuw koppelen (zie beperkingen) |
| Het domein past niet bij het procestype van de versie  | Procestype van de versie of het item van de zaak controleren                    |
| De zaak heeft geen resultaat                           | Brondata in de e-Suite controleren                                              |
| Het resultaat is niet gemapt                           | Resultaat mappen in het tabblad van dat jaar                                    |
| Het resultaattype heeft een andere selectielijstklasse | Resultaatmapping of selectielijstklasse van het resultaattype aanpassen         |

## Beperkingen

- **Nieuwe versies na het koppelen.** Een versie die in OpenZaak wordt gepubliceerd nadat het zaaktype is gekoppeld (een nieuw jaar of een nieuwere versie binnen een jaar), wordt niet automatisch opgepikt. Het tabblad blijft naar de oude versie wijzen, ook als je hetzelfde zaaktype opnieuw kiest. Dit lukt alleen door eerst een ander zaaktype te kiezen en daarna terug te gaan; daarbij gaan alle mappings verloren.
- **Selectielijst 2012.** De Selectielijst-API kent alleen 2017 en 2020. Zaken met een item uit 2012 kunnen nog niet gemigreerd worden.
- **Individuele vernietigingsdatum.** De DMT neemt de vernietigingsdatum uit de e-Suite (`bewaartermijnEinddatum`, of `overbrengenOp` bij bewaren) over als **archiefactiedatum**, ook als die in de e-Suite met de hand is aangepast. Bij een herberekening (bijvoorbeeld na heropenen en opnieuw afsluiten) vervangt OpenZaak die datum door de datum die volgt uit het resultaattype.
- **Opnieuw migreren** verwijdert een eerder gemigreerde zaak en maakt hem opnieuw aan op de versie van zijn jaar. Zaken die niet opnieuw gemigreerd worden, blijven op de versie waarmee ze eerder zijn gemigreerd.
