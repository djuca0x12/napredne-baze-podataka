# Asteroid Observatory

Web aplikacija za praćenje asteroida, koja koristi NASA NeoWs API za pribavljanje podataka o asteroidima u Zemljinoj blizini. Backend čini .NET, sa Neo4j i Redis bazama podataka, dok se za frontend aplikacije koristi React tehnologija. Platforma omogućava pronalaženje asteroida, pregled njihovih karakteristika, poređenje sličnosti, prikaz rang-lista u realnom vremenu i praćenje aktivnosti aplikacije.

## Funkcionalnosti

**Katalog asteroida** — Preuzima podatke o asteroidima bliskim Zemlji iz NASA API-ja. Prikazuje prečnik asteroida, relativnu brzinu, udaljenost pri prolasku, apsolutnu magnitudu (sjajnost), status potencijalne opasnosti i datume narednih bliskih prolazaka. Pozadinska sinhronizacija održava bazu podataka ažurnom u skladu sa predstojećim prolascima asteroida.

**Pretraga asteroida** — Omogućava pronalaženje asteroida prema nazivu, uz keširanje pomoću Redis sistema i invalidaciju keša zasnovanu na verzijama.

**Analiza sličnosti** — Izračunava stepen sličnosti između asteroida na osnovu njihovih karakteristika, uključujući prečnik, apsolutnu magnitudu, klasifikaciju opasnosti, brzinu i udaljenost pri prolasku. Veze sličnosti čuvaju se u Neo4j bazi podataka.

**Rang-liste (Redis leaderboards)** — Omogućava prikaz asteroida sa najvećim prečnikom, najvećom brzinom, najmanjom udaljenošću pri prolasku i najvećom magnitudom (sjajnošću). Rangiranje prema apsolutnoj magnitudi vrši se rastućim redosledom, jer niže vrednosti označavaju veću sjajnost.

**Statistika kontrolne table** — Prikazuje broj potencijalno opasnih asteroida u narednih sedam dana, veličinu aktivnog kataloga, ukupan broj pregleda i pretraga aplikacije, kao i proporcionalni prikaz odnosa između pregleda i pretraga.

**Redis analitika** — Prati ukupnu aktivnost aplikacije, kao i broj pregleda i pretraga pojedinačnih asteroida za svaku sesiju. Redis se koristi i za keširanje, čuvanje rang-lista i upravljanje statističkim brojačima.

**Pozadinska obrada** — Periodično sinhronizuje podatke o asteroidima, uklanja istekle zapise, ponovo izračunava veze sličnosti, invalidira zastarele keširane podatke i ažurira rang-liste.

## Arhitektura
[![Architecture diagram](https://gitdiagram.com/diagram-badge.svg)](https://gitdiagram.com/djuca0x12/napredne-baze-podataka?utm_source=readme&utm_medium=badge)

- ASP.NET Core backend preuzima podatke o asteroidima iz NASA API-ja i trajno čuva podatke o asteroidima, njihovim bliskim prolascima i izračunatim vezama sličnosti u Neo4j bazi podataka.

- Redis se koristi za keširanje, rang-liste (leaderboards) zasnovane na sortiranim skupovima i statistiku aplikacije (ukupan broj pregleda i pretraga). Statistika pojedinačnih asteroida је ograničena na trajanje sesije aplikacije.

- React frontend komunicira sa Web API-jem radi preuzimanja podataka iz kataloga, rezultata pretrage, rang-lista i statistike aplikacije.

## Pokretanje aplikacije

Pokrenuti Neo4j i Redis kontejnere iz direktorijuma koji sadrži datoteku `docker-compose.yml`:

```bash
docker compose up -d
```

Proveriti da li su oba kontejnera pokrenuta:

```bash
docker compose ps
```

### Konfiguracija backend-a

U datoteci `appsettings.Development.json` podesiti parametre za povezivanje sa bazama podataka.

Primer konfiguracije:

```json
{
  "ConnectionStrings": {
    "Neo4j": "bolt://localhost:7687"
  },
  "Neo4j": {
    "User": "neo4j"
  },
  "NasaApi": {
    "BaseUrl": "https://api.nasa.gov/neo/rest/v1/"
  }
}
```

Ostatak osetljivih informacija (api keys, lozinke i slično) pokriva .NET User Secrets, konfigurisan na sledeći način:

```
cd backend
dotnet user-secrets init

dotnet user-secrets set "Neo4j:Password" "password"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
dotnet user-secrets set "NASA:ApiKey" "DEMO_KEY"         
```

Instalirati backend zavisnosti ukoliko već nisu instalirane:

```bash
dotnet add package Neo4j.Driver
dotnet add package StackExchange.Redis
dotnet add package Microsoft.Extensions.Http
```

Pokrenuti backend iz direktorijuma API projekta. API je konfigurisan za rad na adresi:

```text
https://localhost:7080
```

### Podešavanje frontend-a

Preći u direktorijum frontend projekta i instalirati zavisnosti:

```bash
npm install
npm install react-router-dom lucide-react
```

U `.env` datoteci frontend projekta podesiti adresu backend-a:

```env
VITE_API_BASE_URL=https://localhost:7080
```

Pokrenuti Vite razvojni server:

```bash
npm run dev
```

U pregledaču otvoriti lokalnu adresu koju prikaže Vite.

## Pristup bazama podataka, sa primerima koji demonstriraju deo funkcionalnosti

### Neo4j Browser

Neo4j Browser interfejs dostupan je na adresi:

```text
http://localhost:7474/browser/
```

Prijaviti se pomoću korisničkog imena i lozinke podešenih za Neo4j.

Preuzimanje svih čvorova asteroida:

```cypher
MATCH (a:Asteroid)
RETURN a;
```

Pregled čvorova asteroida, bliskih prolazaka i veza sličnosti:

```cypher
MATCH (a:Asteroid)
OPTIONAL MATCH (a)-[h:HAS_APPROACH]->(p:Approach)
OPTIONAL MATCH (a)-[s:SIMILAR_TO]-(b:Asteroid)
RETURN a, h, p, s, b
LIMIT 100;
```

Prilikom pregleda većih skupova podataka koristiti ograničenja broja rezultata kako bi se izbegle nepotrebno zahtevne vizualizacije.

### Redis CLI

Povezivanje sa Redis kontejnerom:

```bash
docker exec -it redis_cache redis-cli
```

Pregled sačuvanih ključeva:

```redis
SCAN 0
```

Pregled zapisa rang-lista:

```redis
ZRANGE leaderboard:closest 0 9 WITHSCORES
ZREVRANGE leaderboard:largest 0 9 WITHSCORES
```

Ostali ključevi rang-lista:

```text
leaderboard:largest
leaderboard:fastest
leaderboard:closest
leaderboard:magnitude
```