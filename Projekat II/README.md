# Hotel
Konfigurisanje backend dela apikacije:
```
dotnet new webapi -n backend
dotnet add package MongoDB.Driver
```

Kreiranje Docker kontejnera:
```
docker run -d --name mongodb -p 27017:27017  -v mongodb_data:/data/db  mongo:latest
```
Pokretanje MongoDB-a preko Docker kontejnera:
```
docker start mongodb
```

Konfigurisanje frontend dela aplikacije:
```
npm create vite@latest . -- --template react
```