# Datamigratie handleiding voor eindgebruikers

## Introductie

De DataMigratieTool (DMT) is een applicatie waarmee e-Suite-data vanuit de database van de e-Suite naar het OpenZaak (OZ) register kan worden gemigreerd. Het ophalen van e-Suite-data uit de database wordt uitgevoerd via de DataExtractieTool (DET). De huidige versie van de DMT is uitsluitend geschikt voor het migreren van _gesloten_ zaken.

## Mapping configureren

Om een migratie te kunnen starten moet eerst een mapping worden geconfigureerd voor de velden die niet direct overgezet kunnen worden. Deze configuratie vindt plaats op twee niveaus:

1. Algemeen (deze configuratie geldt voor _alle_ zaaktypes)
2. Op zaaktype-niveau (deze configuratie geldt alleen voor het geselecteerde zaaktype)

Om een zaaktype te kunnen migreren moet zowel de algemene configuratie als de configuratie van dat specifieke zaaktype ingevuld zijn. De startpagina van de datamigratieapplicatie is de lijst met e-Suite-zaaktypes. Nadat een e-Suite-zaaktype is geselecteerd, wordt de zaaktypepagina geopend.

**Let op:** als de zaaktypekoppeling wordt aangepast nadat er al onderdelen geconfigureerd zijn, worden deze verwijderd op het moment dat de koppeling wijzigt.

### Algemene configuratie

Onderdeel van de algemene configuratie zijn:

- **RSIN:** Vul hier het RSIN-nummer van de gemeente in.
- **Documentstatussen:** De subselectie van documentstatussen verschilt per zaaktype in de e-Suite, maar elke subselectie is onderdeel van één algemene lijst. Map hier alle mogelijke documentstatussen in de e-Suite naar één van de vier vaste opties voor een documentstatus in OZ.

### Configuratie per zaaktype

Voordat de DMT kan worden gebruikt om een bepaald zaaktype te migreren moet dit aan de OZ-kant _volledig_ ingericht zijn (inclusief alle objecten die onderdeel zijn van de migratie). Zaaktypes die geen volledige OZ-inrichting hebben kunnen _niet_ gemigreerd worden.

Om de verdere configuratie voor een zaaktype uit te voeren moet het geselecteerde e-Suite-zaaktype worden gekoppeld aan een OZ-zaaktype. Nadat deze koppeling is opgeslagen kan de rest van de mapping worden geconfigureerd.

#### Versies per selectielijstjaar

Een OZ-zaaktype kan meerdere versies hebben, elk voor één selectielijstjaar (bijvoorbeeld 2017 en 2020). De DMT toont per jaar een tabblad met de nieuwste gepubliceerde versie van dat jaar. Elke zaak wordt gemigreerd met de versie van het jaar uit zijn selectielijstitem, zodat de grondslag gelijk blijft aan de e-Suite.

- Vul de mapping in **elk** tabblad volledig in. Een tabblad met een waarschuwingsicoon is nog niet compleet; zolang er één tabblad niet compleet is, kan de migratie niet starten.
- Met **Mappings kopiëren van** neem je de mappings van een ander jaar over. OZ-types worden gekoppeld op omschrijving; wat niet gekoppeld kan worden, wordt getoond en moet je zelf invullen.
- Een versie die in OZ wordt gepubliceerd _nadat_ het zaaktype is gekoppeld, wordt niet automatisch opgepikt.

Zie [Selectielijsten en grondslag](../selectielijsten/selectielijsten.md) voor de inrichting in OZ, de controles per zaak en de foutmeldingen. Als er in OZ onderdelen ontbreken van de te mappen velden, kunnen deze niet gemapt worden en kan voor dit zaaktype geen migratie worden gestart.  
Voor elk onderdeel van de mapping geldt dat elke e-Suite-optie naar precies één OZ-optie gemapt moet worden. Er kunnen meerdere e-Suite-opties naar dezelfde OZ-optie worden gemapt.

Onderdeel van de configuratie per zaaktype zijn:

- **Status:** Map hier alle mogelijke e-Suite-statussen naar een OZ-statustype voor het geselecteerde zaaktype.
- **Resultaattype:** Map hier alle mogelijke e-Suite-resultaattypes naar een OZ-resultaattype voor het geselecteerde zaaktype. De selectielijstklasse van het OZ-resultaattype moet passen bij het selectielijstitem van de zaken van dat jaar; anders wordt de zaak niet gemigreerd.
- **Besluittype:** Indien van toepassing voor dit zaaktype: map hier alle mogelijke e-Suite-besluittypes naar een OZ-besluittype voor het geselecteerde zaaktype.
- **Publicatieniveau:** Map hier alle mogelijke e-Suite-publicatieniveaus _van een document_ naar een OZ-vertrouwelijkheidaanduiding _van een document_ voor het geselecteerde zaaktype.
- **Documenttype:** Map hier alle mogelijke e-Suite-documenttypes naar een OZ-informatieobjecttype voor het geselecteerde zaaktype.
- **Vertrouwelijkheid:** Map hier alle mogelijke e-Suite-vertrouwelijkheidswaardes _van een zaak_ naar een OZ-vertrouwelijkheidaanduiding _van een zaak_ voor het geselecteerde zaaktype.
- **Informatieobjecttype voor gegenereerde PDF:** Aan elke zaak wordt in OZ een gegenereerde PDF toegevoegd. Deze PDF bevat de volgende informatie:
  - Alle velden die gemigreerd moeten worden maar geen passende plek hebben in OZ.
  - Alle velden die niet optimaal gemigreerd worden. Enkele waardes zijn ingekort tijdens de migratie vanwege lengtebeperkingen van OZ. In de PDF zijn deze waardes volledig terug te vinden.

### Zaakspecifieke autorisatie

In de e-Suite kunnen zaken zaakspecifiek geautoriseerd zijn: alleen bepaalde medewerkers mogen de zaak zien (`geautoriseerdVoorMedewerkers` = ja). Deze autorisatie wordt niet per medewerker gemigreerd (er gaat niets naar PABC of Keycloak). In plaats daarvan:

- **Zaakeigenschap:** zaken die in de e-Suite zaakspecifiek geautoriseerd zijn krijgen bij migratie in OpenZaak de zaakeigenschap `ZAAK_GEAUTORISEERD`. Zaken waarvoor de e-Suite dit niet aangeeft krijgen de eigenschap niet, ook niet als er wel medewerkers bij staan. Wordt een zaak opnieuw gemigreerd, dan bestaat de eigenschap daarna nog steeds maar één keer op de zaak. Lukt het aanmaken van de eigenschap niet, dan mislukt de zaak en wordt deze opgeruimd zoals bij andere onderdelen.
- **Lijst:** op de migratiedetailpagina staat per migratie de lijst "Zaakspecifiek geautoriseerde zaken", met per succesvol gemigreerde zaak het OpenZaak-zaaknummer en de e-Suite gebruikersnamen. Een zaak staat ook in de lijst als de e-Suite geen gebruikersnamen kent. Functioneel beheer kan aan de hand van deze lijst de rechten per zaak inrichten, via de ZAC-interface of via rollen in OpenZaak.

**Let op:**

- Het OpenZaak-zaaktype moet de zaakeigenschap `ZAAK_GEAUTORISEERD` hebben _voordat_ dat zaaktype wordt gemigreerd. Ontbreekt de eigenschap bij een van de versies van het zaaktype, dan kan de migratie niet worden gestart en toont de DMT een melding.
- In ZAC zijn deze zaken na migratie alleen zichtbaar voor medewerkers met de PABC-applicatierol `zaakspecifiek_geautoriseerd`. Geef deze rol aan minimaal één functioneel beheerder, anders ziet niemand deze zaken. Documenten erven in ZAC de vertrouwelijkheidaanduiding van de zaak; in OpenZaak zelf verandert er niets aan de toegang.
- Documenten met een eigen autorisatie (vlag op het document) worden hierin niet meegenomen.
- Meer informatie over de ZAC-kant staat in de [ZAC-handleidingen](https://github.com/infonl/dimpact-zaakafhandelcomponent/wiki/Handleidingen).

## Migreren

Op het moment dat voor alle onderdelen van een zaaktype een mapping is opgeslagen verschijnt de knop **"Migreren"**. Zonder dat de onderdelen van de **Algemene** configuratie volledig zijn ingevuld kan er _geen_ migratie worden gestart. Nadat een migratie is gestart verschijnt bovenin het scherm een melding dat er een migratie actief is. Tijdens een migratierun wordt geen tussentijdse informatie weergegeven over het aantal zaken dat al is verwerkt. Wanneer een migratie is afgerond verdwijnt de melding en wordt de migratie onderaan de zaaktypepagina weergegeven in de tabel met migratiegeschiedenis. Door op de regel van de migratie te klikken wordt de migratiedetailpagina geopend. Hier staat de migratie-informatie op zaakniveau: welke zaken zijn gefaald (en waarom), welke zaken zijn geslaagd en met welk selectielijstjaar (zaaktypeversie) elke zaak is gemigreerd. De foutdetails worden opgeslagen tot een maximum van 10.000 tekens; langere foutmeldingen worden afgekapt.

**Let op:** het is _niet_ mogelijk om meerdere migraties tegelijk te starten, ook niet vanaf meerdere accounts of voor verschillende zaaktypes.

Er bestaan drie soorten migratie knoppen:

1. **Gedeeltelijke hermigratie**  
   Met de optie "Gedeeltelijke hermigratie" worden alleen de zaken gemigreerd die nog niet als succesvol gemigreerd zijn gemarkeerd door de DMT **EN** zaken die hiervoor nog nooit gemigreerd zijn geweest zoals nieuwe recentelijke gesloten zaken.

2. **Alle zaken**  
   Met de optie "Alle zaken" worden _alle_ zaken gemigreerd. Wanneer tijdens een eerdere migratierun al zaken succesvol zijn gemigreerd van de e-Suite naar OZ, worden deze uit OZ verwijderd en _opnieuw_ gemigreerd wanneer deze optie wordt gekozen.

3. **Eén zaak**  
   Met deze optie is het mogelijk om één enkele zaak te migreren op basis van het zaaknummer van de e-Suite. Deze functie is vooral bedoeld om te testen of de mapping van het zaaktype goed is geconfigureerd en om te checken of de gekozen zaak correct in OpenZaak terecht komt. Het wordt aangeraden om hier mee te beginnen voordat een volledige migratie wordt gestart, aangezien dat erg lang kan duren.

### Markering als gemigreerd

Wanneer een zaak volledig en succesvol is gemigreerd, wordt deze via de DET gemarkeerd als "gemigreerd". Als het markeren mislukt, is dit terug te vinden in de migratie record van de betreffende zaak.

### Fouten

De datamigratie applicatie toont een migratiegeschiedenis per zaaktype. Hierin wordt aangegeven welke fout er optreedt als een zaak niet gemigreerd kon worden. Een zaak bestaat uit meerdere onderdelen. Wanneer een zaak niet volledig gemigreerd kan worden, probeert de applicatie de losse onderdelen van de zaak die al zijn aangemaakt in OpenZaak weer te verwijderen. Er zijn situaties waarin dat niet volledig mogelijk is. Het gaat dan vooral om bestanden die gekoppeld zijn aan de zaak. In bepaalde gevallen kan de datamigratie applicatie ook niet aangeven welke bestanden niet opgeruimd konden worden. Dat kan pas aangegeven worden bij een volgende migratie poging. De gebruiker zal deze bestanden dan zelf moeten opzoeken in OpenZaak en handmatig verwijderen.
