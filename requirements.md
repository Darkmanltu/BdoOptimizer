# Programos reikalavimai ir darbų eiga

Žymėjimas: `[x]` – įgyvendinta, `[ ]` – dar reikia įgyvendinti. Dalinai įgyvendintų punktų būsena ir trūkstami darbai nurodyti po jais.

## Privalomi reikalavimai

- [x] Naudoti duomenų bazę su bent trimis susijusiomis lentelėmis.
  - Naudojama PostgreSQL ir Entity Framework Core.
  - Sukurti susiję modeliai ir lentelės: `Item`, `Recipe` ir `RecipeIngredient`.
- [ ] Palaikyti CRUD (Create, Read, Update, Delete) operacijas.
  - Dalinai įgyvendinta: elementą galima gauti pagal ID per `GET /api/items/{id}`.
  - Reikia pridėti `GET` sąrašui, `POST`, `PUT` ir `DELETE` operacijas elementams.
  - Reikia pridėti CRUD operacijas receptams ir receptų ingredientams.
- [x] Pridėti paiešką, kuri vienu metu grąžina susijusius duomenis iš kelių lentelių.
  - `GET /api/recipes/search` grąžina receptą, gaminamą elementą ir ingredientus su kainomis bei apskaičiuotu pelnu.
- [x] Naudoti Entity Framework Core ir LINQ.
  - EF Core naudojamas duomenų kontekstui ir užklausoms; LINQ naudojamas, pavyzdžiui, ieškant elemento pagal ID.
- [x] Sukurti REST API kontrolerius, grąžinančius JSON.
  - Items ir recipes CRUD endpointai, ingredientų valdymas bei receptų paieška grąžina JSON.
- [x] Parašyti unit testus.
  - xUnit testai apima modelio apribojimus, CRUD paslaugas ir API, receptų paiešką bei rinkos failo ir sinchronizavimo logiką.

## Papildomas (bonus) reikalavimas

- [ ] Dinamiškai konstruoti LINQ išraiškas pagal paieškos argumentus.
  - Įgyvendinti kartu su paieškos endpointu, jei paieškos filtrai bus pasirenkami.

## Programos idėja: Black Desert Online crafting optimizavimas

- [x] Sukurti duomenų modelius receptams, gaminamiems elementams ir ingredientams.
- [x] Prijungti Garmoth rinkos duomenų šaltinį ir gauti elementų bei jų kainų informaciją.
  - Šiuo metu rinkos kontroleris pateikia gautų įrašų skaičių ir kelis pavyzdžius; duomenys dar nėra išsaugomi duomenų bazėje.
- [ ] Sinchronizuoti rinkos elementus ir kainas su duomenų baze.
- [ ] Saugoti ir valdyti receptų bei ingredientų duomenis per API.
- [ ] Leisti nurodyti turimas medžiagas ir apskaičiuoti pelningiausius įgyvendinamus receptus.
- [ ] Įvertinti šalutinių produktų skaičiavimą (numatyta vėlesniam etapui).
