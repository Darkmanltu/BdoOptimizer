## Programos reikalavimai

- naudotų jūsų pasirinktą DB, turi būti bent 3 susijusios lentelės (pvz., studentai, grupės, pasirenkami dalykai)
- turi būti palaikomos CRUD (Create, Read, Update, and Delete) operacijos
- turi būti padaryta paieška, kuri grąžina duomenis iš kelių lentelių iškart (pvz., studentai, kurių vardas Jonas, grąžina, studentų duomenis, jų grupės pavadinimą ir pasirenkamus dalykus)
- Reikia naudoti EntityFramework ir LINQ
- bonus, jeigu LINQ expression konstruosite dinamiškai pagal paieškos argumentus
- Vartotojo sąsajos galima nedaryti, užteks REST kontrolerių, kurie duomenis gaus ir grąžins json formatu (pvz., studentų, grupių ir pasirenkamų dalykų kontroleriai, palaikantys GET, PUT, POST, DELETE ir dar kažkas specialaus studentų paieškai
- programa turi turėti unit testus


## Programos Ideja

Programa apie zaidimo BlackDesertOnline crafting systema, apskaiciuoti labiausiai apismokanti recipe crafting is turiu materials. Naudojama recipe bus sudeta ir saugoma duomenu bazei, items gaunami is API tiesisiai kas yra naudoja in central market. Galimi bi product skaiciavimai veliau.