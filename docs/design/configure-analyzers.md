# Návrh: snadné nastavení analyzérů Roslynatoru

Stav: 1. etapa (`rules audit`) je implementovaná, zbytek je návrh.

## Problém

Uživatel přidá NuGet balíčky do `Directory.Build.props` a tím skončí. Vypnuté analyzéry nikdy neuvidí a o těch, které potřebují nastavení, se nedozví. Nastavení je přitom víceméně jednorázové, jen se do něj nikomu nechce.

Čísla z `src/Analyzers.xml` (bez pravidel se stavem `Obsolete` a `Disabled`):

| Balíček | Aktivních pravidel | Vypnutých | z toho bez option | z toho vyžaduje option |
|---|---|---|---|---|
| Roslynator.Analyzers (RCS1) | 196 | 37 | 22 | 15 |
| Roslynator.Formatting.Analyzers (RCS0) | 50 | 50 | 37 | 13 |
| Roslynator.CodeAnalysis.Analyzers (RCS9) | 11 | 0 | 0 | 0 |

- Nástroj řeší jen balíčky, které projekt opravdu používá. Kdo má jen hlavní balíček, rozhoduje o 37 pravidlech, ne o 87.
- I 37 je na ruční procházení moc.
- RCS1254 je opačný případ: je zapnuté, ale bez `roslynator_enum_flag_value_style` nic nehlásí.
- Balíček CodeAnalysis není co nastavovat, takže je mimo rozsah.

## Hlavní myšlenka: neptat se na to, co je vidět v kódu

Průvodce s 37 nebo 87 otázkami by nikdo nedokončil. Většinu odpovědí ale obsahuje samotný kód. Nástroj může vypnutá pravidla zkušebně spustit a spočítat nálezy:

| Výsledek | Co nástroj udělá |
|---|---|
| Pravidlo bez option, 0 nálezů | Navrhne zapnout, nic to nestojí |
| Pravidlo bez option, nějaké nálezy | Zeptá se a ukáže počet nálezů a příklad |
| Pravidlo s option, jedna hodnota jasně převažuje | Navrhne zapnout s touto hodnotou |
| Pravidlo s option, kód je nejednotný | Zeptá se a ukáže počty pro každou hodnotu |
| Pravidlo s option, žádný výskyt | Nechá nerozhodnuté a vypíše v souhrnu |

Ptá se tedy jen tam, kde je opravdu o čem rozhodovat.

### Jak spustit pravidlo, když neznám hodnotu option

Vyzkouší se všechny hodnoty. Analyzér hlásí místa, která nastavené hodnotě **nevyhovují**, takže hodnota s nejméně nálezy odpovídá tomu, jak je kód už napsaný. Příklad pro RCS1078 (čísla jsou ilustrativní):

| Zkoušená hodnota | Nálezů | Význam |
|---|---|---|
| `literal` | 12 | 12 míst používá `string.Empty` |
| `field` | 340 | 340 míst používá `""` |

Kód tedy používá `""` a návrh je `literal`.

Option s výčtem hodnot mají nejvýše 3 hodnoty. V jednom průchodu lze nastavit všechny options najednou, takže stačí zhruba 3 průchody analýzou, ne jeden na každou kombinaci.

Takto se nedá rozhodnout:

- **Číselná option** (`max_line_length`, `tab_length`): použije se výchozí hodnota nebo dotaz.
- **Kód bez jediného výskytu**, například nový projekt: není z čeho odvozovat, pravidlo zůstane nerozhodnuté.
- **Pravidlo s více options** (RCS1016): 3 průchody neprojdou všechny kombinace, bude potřeba zvláštní zacházení.

## Varianty

| | Varianta | Pro | Proti |
|---|---|---|---|
| A | Hotové presety `.editorconfig` ke stažení | Skoro žádná práce | Nezná kód uživatele, neumí audit, u stylových pravidel jen hádá |
| B | Příkaz ve stávajícím CLI | Umí načíst solution a spustit analyzéry, funguje i v CI | Terminál je na delší procházení méně pohodlný |
| C | Samostatný CLI nástroj | Čisté oddělení | Další balíček, duplicitní načítání solution, hůř se hledá |
| D | Webový konfigurátor na stránce s dokumentací | Opravdu jen klikání, hezké ukázky před/po | Nevidí kód, takže nic neodvodí a zbývají desítky otázek |
| E | Skill pro AI agenta | Umí vysvětlovat a vést dialog | Jen pro uživatele agentů, sám o sobě nespolehlivě počítá |

**Rozhodnuto: B.** Skill (E) se teď neřeší.

- *Patří to do stávajícího CLI?* Ano. Načtení solution, spouštění analyzérů i jejich zavádění z referencí projektu tam už jsou.
- *Musí se něco instalovat?* Ne. S .NET SDK 10 a novějším jde nástroj spustit jednorázově: `dnx Roslynator.DotNet.Cli rules configure`.

## Dva příkazy: rules configure a rules audit

```text
roslynator rules configure [<PROJECT|SOLUTION>]
roslynator rules audit [<PROJECT|SOLUTION>]
```

| | `rules configure` | `rules audit` |
|---|---|---|
| Otázka | Jaké nastavení odpovídá mému kódu? | Na co jsem v nastavení zapomněl a co v něm nedává smysl? |
| Porovnává | pravidla s kódem | konfiguraci se seznamem pravidel |
| Spouští analyzéry | ano | ne, jen s `--fix`, když je potřeba zjistit hodnotu z kódu |
| Výstup | upravený `.editorconfig`, s `--dry-run` jen výpis změn | seznam problémů, s `--fix` i jejich oprava |
| Kdy | jednou na začátku, pak podle výsledku auditu | kdykoli, po aktualizaci balíčku, v CI |

Skupina `rules` odděluje tyto příkazy od obecných (`analyze`, `fix`, `format`…).

### Vnořené příkazy

CommandLineParser 2.8.0 je přímo nepodporuje, ale dají se obejít. Verb může mít v názvu mezeru (`[Verb("rules audit")]`) a první dva argumenty se před parsováním spojí do jednoho. Ověřeno prototypem na stejné verzi knihovny, včetně options, hodnot a chybných vstupů.

Upravit je potřeba:

- `Program.Main`: spojit argumenty hned na začátku, aby to platilo i pro `--help`,
- `roslynator help rules audit`: stejné spojení,
- samotné `roslynator rules`: místo chyby vypsat podpříkazy,
- generátor dokumentace a odkazy na web: v názvu souboru a URL nahradit mezeru pomlčkou.

## Režimy rules configure

| Režim | Co zapne | Ptá se |
|---|---|---|
| `--mode suggest` | jen to, co kód už splňuje, nebo kde jedna hodnota jasně převažuje | ne |
| `--mode all` | všechno, co zapnout jde, bez ohledu na počet nálezů | ne |
| `--mode ask` (výchozí) | totéž co `suggest` a na zbytek se zeptá | ano |

Společné parametry: `--severity suggestion|warning|error` (výchozí `suggestion`) a `--dry-run`.

Když nástroj neběží v interaktivním terminálu, chová se `ask` jako `suggest`.

„Zapni všechno jako warning“ je tedy `rules configure --mode all --severity warning`. Ani tento režim se neobejde bez analýzy kódu, protože:

- **Pravidla s option** potřebují hodnotu. Vezme se ta s nejméně nálezy. Bez výskytu v kódu zůstane pravidlo vypnuté a vypíše se.
- **Protichůdná pravidla** nejde zapnout obě. Zapne se to s méně nálezy, viz níže.

Totéž by zkusila i AI, ale hodnoty by odhadovala z několika souborů. Nástroj je spočítá na celém kódu.

Pozor: s `TreatWarningsAsErrors` může `--mode all --severity warning` shodit build. Nástroj na to má upozornit a předem ukázat počet nálezů.

### Pravidla, která se vylučují

Většinu dvojic už nahradily options, několik jich ale zbylo. V metadatech to zachycené není a pro žádnou z nich dnes neexistuje pravidlo s option. Na zkušebním kódu s verzí 5.1.1 se potvrdily tyto:

| Pravidlo | Proti němu | Spor |
|---|---|---|
| RCS0044 | RCS0045 | CRLF × LF |
| RCS0012 | RCS0036 | přidat × odebrat prázdný řádek mezi jednořádkovými deklaracemi stejného druhu |
| RCS1002 | RCS1007 | odebrat × přidat složené závorky |
| RCS1003 | RCS1004 | přidat × odebrat složené závorky u `if-else`, kde je má jen část větví |
| RCS1004 | RCS1007, RCS1126 | odebrat × přidat složené závorky u `if-else` |
| RCS1111 | RCS1031 | přidat × odebrat složené závorky v sekci `switch` s více příkazy |

RCS1031 je ve výchozím stavu zapnuté, takže se s ním střetne každý, kdo si zapne RCS1111 ([dotnet/roslynator#651](https://github.com/dotnet/roslynator/issues/651)).

Seznam vznikl z podezřelých názvů, nemusí být úplný. Úplnější kontrola: zapnout všechna pravidla na ukázkách `After` z `Analyzers.xml` a hledat, co hlásí nález na výsledku jiného pravidla.

**Samostatný úkol:** nahradit tyto dvojice jedním pravidlem s option a stará pravidla zrušit. Nástroj na to nemusí čekat, dočasně mu stačí pevný seznam dvojic. Uživatelé starších verzí balíčku ho budou potřebovat i potom.

Ukázka průvodce (čísla jsou ilustrativní):

```text
37 vypnutých pravidel: 21 návrhů, 7 otázek, 9 bez výskytu v kódu

[1/7] RCS1078  Use "" or 'string.Empty'
  literal  ""             140 nálezů k opravě
  field    string.Empty   210 nálezů k opravě

  [1] literal   [2] field   [n] nechat vypnuté   [s] přeskočit   [?] ukázka
```

Ukázky se vezmou z elementů `Samples` v `Analyzers.xml`. Chybí jen u 9 aktivních pravidel.

## Audit

Porovnává konfiguraci s metadaty a vypíše seznam problémů. Hodí se hlavně pro toho, kdo už nastavení má. Hlásí:

1. vypnutá pravidla, o kterých v konfiguraci není žádný záznam, a zvlášť ta, která ho mají jen pro některé soubory,
2. zapnutá pravidla, kterým chybí povinná option,
3. nastavené options, jejichž pravidlo je vypnuté,
4. záznamy pro pravidla, ke kterým není analyzér: zrušená pravidla a neznámá id, třeba překlepy,
5. duplicitní klíče a pravidla, která si odporují,
6. neplatné hodnoty options a záznamy mimo sekci, které se v `.editorconfig` ignorují.

Ukázka výstupu:

```text
Configured rules with no matching analyzer (1):
  .editorconfig(105): RCS0022 Add new line after opening brace of empty block (Use RCS0021 instead)

Options of disabled rules (1):
  .editorconfig(80): roslynator_equals_token_new_line is set but RCS0052 is not enabled

Rules disabled by default, not configured (1):
  RCS1174 Remove redundant async/await
```

Audit bez parametrů nic nemění, aby šel bezpečně pustit v CI. S `--fix` problémy opraví:

| Problém | Co udělá `--fix` |
|---|---|
| Zapnutému pravidlu chybí povinná option | zjistí hodnotu z kódu a doplní ji, při nejasném výsledku jen vypíše |
| Option je nastavená, pravidlo nemá záznam | zapne pravidlo ve všech sekcích, kde je to potřeba, a vypíše ho. Výjimka je `roslynator_tab_length`, tu používají i opravy a refaktoringy |
| Option je nastavená, pravidlo má `none` | nic, je to rozhodnutí uživatele a audit to nehlásí |
| Záznam pro zrušené pravidlo | smaže ho, a pokud má pravidlo náhradu, vypíše ji |
| Záznam s neznámým id | nic, může to být překlep a uživatel mohl myslet jiné pravidlo |
| Duplicitní klíč | nechá poslední výskyt, ten dnes platí |
| Zapnutá protichůdná pravidla | zjistí z kódu, které nechat, druhému nastaví `none` |
| Vypnuté pravidlo bez záznamu | nic, odkáže na `rules configure` |

Poslední řádek není chyba v nastavení, ale nerozhodnutá věc. `rules configure` proto vždy řeší **jen nerozhodnutá pravidla** a na existující záznamy nesahá. Dá se tak pustit znovu po každé aktualizaci.

Aby `--fix` neuškodil:

- Mění jen soubory v git repozitáři, případně ve složce se solution, když repozitář není. Ostatní problémy jen vypíše.
- Zrušené pravidlo nesmaže ze společného souboru, když se kontroluje jen část solution. Jiný projekt může používat starší analyzéry.
- Options zohlední, jen když opravdu platí pro některý kontrolovaný soubor.

Až bude hotový `rules configure`, vypíše se na konci auditu příkaz, kterým se dá pokračovat.

Nenulový návratový kód pro CI vrátí jen na vyžádání, s parametrem `--fail-on-issues`. Nerozhodnutá pravidla se do něj nepočítají, jinak by CI padalo každému novému projektu.

**Rozhodnutí se pamatuje přímo v `.editorconfig`.** Když uživatel pravidlo odmítne, zapíše se `severity = none`. Chybějící záznam znamená „ještě nerozhodnuto“. Není potřeba další stavový soubor a po aktualizaci balíčku audit sám ukáže nová pravidla.

### Vyzkoušeno na tomto repu

Jednorázový skript porovnal kořenový `.editorconfig` s metadaty (vnořené soubory jsem prošel ručně):

- 27 vypnutých pravidel nemá žádný záznam: 15 formátovacích a 12 obecných, například RCS1046, RCS1174, RCS1198 a RCS1208. RCS1223 je navíc zapnuté jen v některých složkách.
- `roslynator_equals_token_new_line = before` nic nedělá, protože RCS0052 není zapnuté.
- `roslynator_null_check_style` je v souboru dvakrát.
- 15 záznamů patří pravidlům se stavem `Obsolete` nebo `Disabled`, například RCS1008 až RCS1010.

## Technické řešení

**Obecné jádro.** Údaje o pravidlech mají dva zdroje:

| Zdroj | Co obsahuje | Platí pro |
|---|---|---|
| Knihovna analyzérů v projektu uživatele | id, název, výchozí závažnost, zda je zapnuté | jakýkoli analyzér |
| `Analyzers.xml` přibalený přímo do CLI | options, ukázky, vylučující se pravidla, zrušená pravidla | jen Roslynator |

Jádro pracuje s prvním zdrojem a druhý je volitelný doplněk. Pro cizí analyzéry by tak fungovalo zapínání podle počtu nálezů i hledání nerozhodnutých pravidel. Chyběly by jen options a ukázky. První verze zpracuje jen pravidla Roslynatoru.

**Rozdílné verze CLI a analyzérů.** V NuGet balíčku analyzérů `Analyzers.xml` ani `ConfigOptions.xml` nejsou. Z knihovny uživatele se dají přečíst jen standardní údaje Roslynu, takže sedí jen seznam pravidel, názvy a výchozí závažnosti. Options, ukázky, vylučující se dvojice a zrušená pravidla odpovídají verzi CLI a mohou být zastaralé. To je přijaté omezení. Pravidlo Roslynatoru, které CLI nezná, se nesmí navrhnout jako „0 nálezů, zapnout“, protože mu může chybět povinná option. Vypíše se zvlášť s doporučením aktualizovat CLI.

**Aktuální konfigurace.** Efektivní nastavení se zjistí přes Roslyn, aby seděly vnořené `.editorconfig` i `.globalconfig`.

**Hromadná závažnost.** `dotnet_analyzer_diagnostic.severity` a varianta s kategorií mění jen pravidla zapnutá ve výchozím stavu, vypnuté pravidlo nezapnou (ověřeno). Nerozhodnutých pravidel se tedy netýkají. Audit jen bere v úvahu, že hodnotou `none` jde pravidla hromadně vypnout.

**Zkušební průchody.** `CodeAnalyzer` dnes předává analyzérům `project.AnalyzerOptions`. Pro zkoušku se nahradí obalem, který podstrčí hodnoty options a závažnosti jen v paměti. Soubory uživatele se nemění.

**Rychlost.** Změřeno jednou na `src/Roslynator.sln` (42 projektů, 14 jader): průchod trval 7 s, s načtením solution 11,5 s. Tři průchody by tedy vyšly na desítky sekund, se zapnutými všemi pravidly o něco víc. Uvnitř projektu už analýza běží paralelně, projekty jdou po jednom. Paralelní zpracování projektů je rezerva, v první verzi asi nebude potřeba.

**Zápis.** Existující klíč se upraví na místě, nové se přidají do sekce pro C#. Komentáře a pořadí zůstanou. Vnořené soubory se nemění, jen se vypíše, že něco přepisují.

**Který soubor změnit.** Existující záznam se opravuje tam, kde je. Nová rozhodnutí z `rules configure` se zapíšou do nejvyššího `.editorconfig`, který platí pro všechny kontrolované soubory a leží v repozitáři. Když takový není, musí ho uživatel zadat, například přes `--config-file`.

## Rozdělení práce

1. **Hotovo: vnořené příkazy a `rules audit`.** Obecné jádro, metadata, čtení konfigurace, výpis a `--fix` pro opravy, které nepotřebují kód.
2. **`rules configure` bez otázek.** Zkušební průchody, zápis, režimy `suggest` a `all`, `--dry-run`. Tím se doplní i zbytek `rules audit --fix`.
3. **`rules configure --mode ask`.** Otázky na nejednoznačné případy, s ukázkami.

Průvodce je záměrně až po odvození z kódu. Bez něj by to byl jen dlouhý dotazník.

## Mimo rozsah

- **Analyzéry jiných výrobců.** Jádro na ně bude připravené, ale první verze je nezpracuje.
- **Refaktoringy a opravy chyb kompilátoru.** Nebudou se řešit vůbec.
- **Skill a výstup v JSON.** JSON by sloužil hlavně skillu a skriptům, dá se přidat později.
- **Kolize s pravidly `IDE*`**, například RCS1264 × IDE0007/IDE0008. Kandidát na pozdější rozšíření.

## Rozhodnuto

- Nově zapnutá pravidla dostanou `suggestion`, změnit to jde přes `--severity`.
- Hodnota „jasně převažuje“ od 90 % výskytů. V kódu to bude nastavitelná hodnota na jednom místě, ne parametr CLI.
- Výchozí režim je `ask`.
- Audit umí `--fix`, bez něj nic nemění.
- Audit vrací nenulový návratový kód jen na vyžádání.

## Otevřené otázky

Žádné. Názvy `rules configure` a `rules audit` se dají do vydání kdykoli změnit.

## Související

- [dotnet/roslynator#832](https://github.com/dotnet/roslynator/issues/832): zapnutí všech formátovacích pravidel, uživatelé popisují přesně tento problém
- [dotnet/roslynator#754](https://github.com/dotnet/roslynator/issues/754): chybějící úvodní návod
- `ROS0003` má hlásit chybějící povinnou option. Je ale ve výchozím stavu vypnuté a ve vydaných verzích 8 z 29 pravidel nekontroluje. Opravuje to [dotnet/roslynator#1906](https://github.com/dotnet/roslynator/pull/1906). Audit se na něj nemá spoléhat, protože uživatel může mít starší verzi.
