# Foil Force: Full Send – läget (16 dec 2026)

Kitefoilrace med "riktig" fysik i lågpolystil. Unity 6000.6.7f1, built-in render pipeline, Linear färgrymd, gamla Input Manager, IMGUI. Namespace `FoilForce`.

## Arbetsregler
- **Svara på svenska**, med svenska meny- och knappnamn. Kort och konkret rapport.
- **Inga skärmbilder** – Arvid testar själv i Unity. Fråga hellre än att gissa visuellt.
- **Ändra aldrig skript medan Unity är i Play.** Kolla med `lage` först (se Fjärrstyrning).
- Flera Claude-samtal kan arbeta i projektet samtidigt. Läs `git status` och filen på nytt innan du ändrar, och skriv inte över andras ändringar.
- Efter en ändring: `refresh`, vänta, `lage` ska visa 0 kompileringsfel. Shaders kontrolleras med `Foil Force/Kontrollera shaders och modeller`. Avsluta med `File/Save Project`.
- Säg tydligt vad som är testat och vad Arvid behöver titta på.
- Mapp- och filnamn på svenska utan å, ä, ö.
- Speedo Mopeedo (`C:\Users\Windows\Moppespelet`) är ett eget projekt. Ändra inget där härifrån.

## Så hänger det ihop (`Assets/FoilForce/Scripts/`)
- `Spel.cs` är den enda MonoBehaviour. Bygger allt i kod, kör fasta steg (0,02 s), byter läge (Kor, Paus, Repris, Resultat). Startar av sig själv i vilken scen som helst.
- `Fysik/KiteFoilFysik.cs` kite, linor, bräda och foil. Ren matematik utan scen, går att provköra utanför Unity. `Vind.cs`, `Lage.cs` (allt som ritas och spelas in).
- `Lopp/Bana.cs` märkenas platser och linjerna som ska korsas, `Deltagare.cs` regler och tider, `Inspelning.cs` + `Repris.cs` pausreprisen (90 s).
- `Lopp/Vagvisning.cs` räknar ut bästa kurs, kiteläge och uppmaning. `Varld/Hjalplinjer.cs` ritar ringen, vägpilarna, vindfönstret och vindpartiklarna.
- `Akare/Robot.cs` motståndarna (samma fysik som spelaren), `AkarModell.cs` åkare, kite, bräda och foil.
- `Kamera/Kameror.cs`, `Kontroller/Tummar.cs`, `Meny/Hud.cs`, `Varld/Bygge.cs` (meshbyggare) och `Varld.cs`.
- Shaders ligger i `Resources/` så att de följer med i bygget: Lagpoly, Vatten, Himmel, Spar.

## Hav, väder och fåglar (`Scripts/Varld/`)
- `Hav.cs` + `Resources/Hav.cginc`: vågorna. **Formeln finns på båda ställena och måste vara identisk**, annars svävar bojar och åkare. Höjden beror bara på plats och tid (reprisen). Spegling är en extra kamera, av på mobil från början.
- `Stamning.cs`: årstid × tid på dygnet × väder. Globala färger sätts med `V()` (räknar om till Linear).
- `Botten.cs`: botten, öar, träd, stugor. `Botten.Hojd(x,z)` används även av fysiken (grundstötning).
- `Stank.cs`: stänk, plask, flygskum, regn, snö. Räknas ur tiden och inspelningen, inga partikelsystem.
- `Faglar.cs`: flockar i fasta steg, sparas i inspelningen. Modellerna i `Resources/Faglar/` är kopior från Speedo Mopeedo.
- Fall: `KiteFoilFysik.Ramla()` (kiten i vattnet i fart, hård krock, grund, för mycket sidkraft). `FallLangd` 2,6 s.
- `Fysik/Vagfoljning.cs`: åkaren trycker ner brädan i vågdalen och drar upp den över toppen, smäller ibland i (knuff + litet plask). **Syns bara, påverkar inte farten.** `Dal`, `Topp`, `Lagt` (fler smällar), `Knuff`. Sparas i `Lage` (`pump`, `nos`, `klar`).
- `KANTIGHET` i `Hav.cginc`: 0 = mjukt vatten, 1 = lågpolytrianglar.
- Det som ligger på vattnet ritas med shadern `SparVatten`, som lyfter hörnen till vågen.
- `Foil Force/Kontrollera shaders och modeller` skriver `Fjarr/kontroll.txt`.

## Fjärrstyrning av editorn
Skriv kommandon (ett per rad) i `Fjarr/kommando.txt`. Svaret kommer i `Fjarr/svar.txt` inom ett par sekunder, även när Unity inte har fokus. Skriptet är `Scripts/Editor/Fjarr.cs`.
- `lage` Play, kompilering, fel och scen. Fråga alltid detta innan skript ändras.
- `refresh`, `kompilera` vägrar medan Unity är i Play. `play`, `stopp`. Fråga Arvid innan Play stoppas.
- Menyvägar, t.ex. `File/Save Project` och `Foil Force/Öppna banan`.
- Kommandon äldre än 3 minuter hoppas över.

## Utrustning (foilar och brädor)
- Källan är `Blender/bygg_utrustning.py` (mått och former) som skriver `Blender/Utrustning.blend` och FBX-filerna. FBX ligger i `Resources/Utrustning/`: `Foil_Glidaren`, `Foil_Pilen`, `Foil_Klassikern`, `Brada_Race136`, `Brada_Race128`, `Brada_Skate120`, `Brada_Ficka90`.
- Egna former och namn, efter publicerade mått (R6, V4/V5, Bullet 3; Groove Radical och Skate, Raze 6, Sabfoil). Antagna mått står i skriptet.
- Fram = +Z. Varje del har nollpunkten i sitt fäste. Mastens topp = brädans undersida. `*_faste_fram`, `*_faste_bak`, `*_fuselagefaste`, `*_mastfaste`, `*_fot_fram`, `*_fot_bak` är fästpunkter. På `Skate120` och `Ficka90` ska `*_mast_tuttle` döljas (brädorna är 3 cm tjocka).
- `Foil Force/Bygg visningsscenen för utrustning` bygger `Scenes/Utrustning.unity` och skriver måtten till `Fjarr/utrustning.txt`.
- **Inte inkopplat i spelet än**: `AkarModell` ritar fortfarande sin egen bräda och foil, och fysiken har en enda foil.

## Kiten i sektioner (Race11)
- `Blender/bygg_kite.py` skriver `Kite_Race11.blend` och `Resources/Kite/Kite_Race11.fbx`. Mått från R1 V5 11 m (65 celler, spann 8,92 m, rotkorda 1,6 m, projicerad yta 9,8 m2). Egen form, profil och färg.
- **UV är hörnens adress** (sprygel, profilpunkt). Hörn får flyttas i Blender men inte läggas till, raderas eller få nya UV.
- `Akare/KiteForm.cs`: 13 sektioner med `Tryck` och `Vik`, plus `Resning` och `Hojd` för marken. Ren matematik. `KiteLuft` i samma fil räknar luften i fasta steg. Sektion 12 = åkarens vänster.
- `Akare/KiteModell.cs` ritar duk och stallinor. `Akare/KiteTest.cs` är testscenen `Scenes/Kitetest` (spelet startar inte där). Menyer: `Foil Force/Öppna testscenen för kiten`, `Bygg testscenen för kiten` (skriver `Fjarr/kite.txt`).
- **Inte inkopplad i spelet än**: `AkarModell` ritar fortfarande sin egen stela kite, och trycket påverkar inte draget. `KiteLuft.Barande()` är tänkt för det.

## GitHub
`https://github.com/arvidsoderholm-lgtm/FoilForce.git`, grenen `main`. `Library`, byggen och `Fjarr/` följer inte med (`.gitignore`).
- Git LFS är på (`.gitattributes`): fbx, blend, obj, ljud, psd/tga/tif/exr/hdr och film. png och jpg går som vanligt.
- Spara till git bara när Arvid ber om det.

## Koordinater
Vinden kommer från norr (+z) och blåser mot -z. +x är öster. 1 enhet = 1 meter.

## Viktiga värden i fysiken
- `Forlatande` 0,7: hur lite kiten bromsar mitt i ett slag (0 = hård verklighet).
- `MaxDrag` 1900 N, `Yta` beror på vindstyrkan, `Linor` 16 m.
- Trim per bomläge: släppt -0,5°, mitten 5°, indragen 15°. Stall vid 16,5° när bommen är mer än 35 % indragen.
- `Flyt` byggs upp på ungefär 12 s rak kurs och minskar foilens motstånd.

- Uppmätta bästa vinklar: kryss 47°, läns 131°, kiten vid 66° i fönstret (`Vagvisning`). Mät om dem när fysiken ändras.

## Styrning
- Kitens joystick åt höger = kiten svänger medurs, på alla kurser (som bommens högra sida). Röd ände vänster, blå höger.

## Provköra utan Unity
Fysiken, robotarna och vågföljningen är ren matematik. Kompilera skripten (utom `Editor/`) med `csc.dll` i Unitys `Editor/Data/DotNetSdk/sdk/*/Roslyn/bincore/`, med referenserna ur `Library/Bee/artifacts/*.dag/Assembly-CSharp.rsp`, och kör med `dotnet.exe` i `DotNetSdk`. `Quaternion` fungerar inte där, men `Mathf` och `Vector3` gör det. Jämför åkarnas platser före och efter för att se att en visuell ändring inte påverkar farten.

## Unity-fällor
- Anropa aldrig Unitys API i konstruktorer eller fältinitierare som `Spel` använder (det stoppade första starten).

## Status
- Startar i Unity. Provkört utanför Unity: åkarna tar sig runt hela banan i 10, 14 och 18 knop. Inte testat på telefon än.
- Modellerna är utkast byggda i kod. Kan ersättas med FBX från Blender.

- Mjukt vatten (`KANTIGHET` 0) och vågföljningen (15 dec) kompilerar och startar utan fel. Arvid har inte sagt hur de ser ut än: fråga om krusningarna, benens längd, rörelsens storlek i hård vind och stänket vid smällarna.
- Smällar per åkare: ungefär var 17:e sekund i 14 knop, var 6:e i 25 knop, nästan aldrig i svag vind.

## Senare
- Vågföljningen ska kanske bli något man styr själv. Än så länge är den bara en visuell effekt.
- Banverktygen från Speedo Mopeedo (Blender) för att forma öar och botten. Vågor som bryter mot stränderna. Ljud.
