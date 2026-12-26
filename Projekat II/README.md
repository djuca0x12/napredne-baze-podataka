# Hotel
Konfigurisanje backend dela apikacije:
```
dotnet new webapi -n backend
dotnet add package MongoDB.Driver
```

Pokretanje MongoDB-a preko Docker kontejnera:
```
docker run -d --name mongodb -p 27017:27017  -v mongodb_data:/data/db  mongo:latest
```

Konfigurisanje frontend dela aplikacije:
```
npm create vite@latest . -- --template react
```