
using AsteroidTracker.Code;
using AsteroidTracker.Models;
using Neo4j.Driver;

namespace AsteroidTracker.Services;

// Komunicira sa Neo4J radi cuvanja podataka.
public class Neo4jAsteroidRepository
{
    // Objekat preko kog komuniciramo sa bazom!
    private readonly IDriver _driver;

    public Neo4jAsteroidRepository(IDriver driver)
    {
        _driver = driver;
    }

    // Cuva asteroide i njihove prilaske.
    public async Task SaveAsteroidsAsync(
        List<AsteroidModel> asteroids)
    {
        if (asteroids.Count == 0)
            return;

        await using var session = _driver.AsyncSession();

        await session.ExecuteWriteAsync(async tx =>
        {
            var result = await tx.RunAsync(
                """
                UNWIND $asteroids AS a

                MERGE (n:Asteroid {id: a.id})

                SET n.name = a.name,
                    n.isHazardous = a.isHazardous,
                    n.diameterMaxKm = a.diameterMaxKm,
                    n.diameterMinKm = a.diameterMinKm,
                    n.absoluteMagnitude = a.absoluteMagnitude,
                    n.updatedAt = datetime()

                WITH n, a
                UNWIND a.approaches AS p

                MERGE (ap:Approach {approachId: p.approachId})

                SET ap.date = p.date,
                    ap.epochDateCloseApproach = p.epochDateCloseApproach,
                    ap.missDistance = p.missDistance,
                    ap.relativeVelocityKps = p.relativeVelocityKps,
                    ap.orbitingBody = p.orbitingBody

                MERGE (n)-[:HAS_APPROACH]->(ap)
                """,
                new
                {
                    asteroids = asteroids.Select(a => new
                    {
                        id = a.Id,
                        name = a.Name,
                        isHazardous = a.IsHazardous,
                        diameterMaxKm = a.DiameterMaxKm,
                        diameterMinKm = a.DiameterMinKm,
                        absoluteMagnitude = a.AbsoluteMagnitude,

                        approaches = a.Approaches.Select(p => new
                        {
                            approachId = p.ApproachId,
                            date = p.Date,
                            epochDateCloseApproach = p.EpochDateCloseApproach,
                            missDistance = p.MissDistance,
                            relativeVelocityKps = p.RelativeVelocityKps,
                            orbitingBody = p.OrbitingBody
                        }).ToList()
                    }).ToList()
                });

            await result.ConsumeAsync();
        });
    }

    // Cuva vec izracunate slicnosti izmedju parova asteroida.
    public async Task SaveSimilaritiesAsync(
        List<AsteroidSimilarityModel> similarities)
    {
        if (similarities == null || similarities.Count == 0)
        return;

        // Kreiramo granu SIMILAR_TO samo ukoliko je
        // vrednost slicnosti po nekom parametru veca od 85% (0.85)!
        var filteredSimilarities = similarities
            .Where(s => 
                (s.DiameterSimilarity.HasValue && s.DiameterSimilarity.Value >= 0.85) ||
                (s.AbsoluteMagnitudeSimilarity.HasValue && s.AbsoluteMagnitudeSimilarity.Value >= 0.85) ||
                (s.HazardStatusSimilarity.HasValue && s.HazardStatusSimilarity.Value >= 0.85) ||
                (s.VelocitySimilarity.HasValue && s.VelocitySimilarity.Value >= 0.85) ||
                (s.MissDistanceSimilarity.HasValue && s.MissDistanceSimilarity.Value >= 0.85))
            .Select(s =>
            {
                // Cuvamo samo jedan smer relacije (Abecedno poređenje ID-jeva)
                bool firstComesFirst =
                    string.CompareOrdinal(
                        s.FirstAsteroidId,
                        s.SecondAsteroidId) < 0;

                return new
                {
                    firstId = firstComesFirst
                        ? s.FirstAsteroidId
                        : s.SecondAsteroidId,

                    secondId = firstComesFirst
                        ? s.SecondAsteroidId
                        : s.FirstAsteroidId,

                    overallSimilarity = s.OverallSimilarity,
                    diameterSimilarity = s.DiameterSimilarity,
                    absoluteMagnitudeSimilarity = s.AbsoluteMagnitudeSimilarity,
                    hazardStatusSimilarity = s.HazardStatusSimilarity,
                    velocitySimilarity = s.VelocitySimilarity,
                    missDistanceSimilarity = s.MissDistanceSimilarity
                };
            })
            .ToList();

        // Ako nakon filtriranja nemamo nijedan par koji zadovoljava uslov,
        //  prekidamo rad
        if (filteredSimilarities.Count == 0)
            return;

        await using var session = _driver.AsyncSession();

        await session.ExecuteWriteAsync(async tx =>
        {
            var result = await tx.RunAsync(
                """
                UNWIND $similarities AS s

                MATCH (a:Asteroid {id: s.firstId})
                MATCH (b:Asteroid {id: s.secondId})

                MERGE (a)-[r:SIMILAR_TO]->(b)

                SET r.overallSimilarity = s.overallSimilarity,
                    r.diameterSimilarity = s.diameterSimilarity,
                    r.absoluteMagnitudeSimilarity = s.absoluteMagnitudeSimilarity,
                    r.hazardStatusSimilarity = s.hazardStatusSimilarity,
                    r.velocitySimilarity = s.velocitySimilarity,
                    r.missDistanceSimilarity = s.missDistanceSimilarity,
                    r.updatedAt = datetime()
                """,
                new
                {
                    similarities = filteredSimilarities
                });

            await result.ConsumeAsync();
        });
    }

    // Vraca sve asteroide iz baze, sa podacima
    // o njihovim prilazima.
    public async Task<List<AsteroidModel>> GetAllAsteroidsAsync()
    {
        await using var session = _driver.AsyncSession();

        // ExecuteReadAsync - koristimo ovo jer vrsimo samo citanje,
        // a ne upis
        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync(
                """
                MATCH (a:Asteroid)
                OPTIONAL MATCH (a)-[:HAS_APPROACH]->(p:Approach)

                RETURN a, collect(p) AS approaches
                """);

            var records = await queryResult.ToListAsync();

            var asteroids = new List<AsteroidModel>();

            foreach (var record in records)
            {
                var asteroidNode = record["a"].As<INode>();

                var asteroid = new AsteroidModel
                {
                    Id = asteroidNode.Properties["id"].As<string>(),
                    Name = asteroidNode.Properties["name"].As<string>(),
                    DiameterMinKm = Convert.ToDouble(
                        asteroidNode.Properties["diameterMinKm"]),
                    DiameterMaxKm = Convert.ToDouble(
                        asteroidNode.Properties["diameterMaxKm"]),
                    AbsoluteMagnitude = Convert.ToDouble(
                        asteroidNode.Properties["absoluteMagnitude"]),
                    IsHazardous = Convert.ToBoolean(
                        asteroidNode.Properties["isHazardous"])
                };

                var approachNodes = record["approaches"]
                    .As<List<INode>>();

                foreach (var approachNode in approachNodes)
                {
                    // OPTIONAL MATCH moze vratiti null element
                    // ako asteroid nema nijedan prilazak.
                    if (approachNode == null)
                        continue;

                    asteroid.Approaches.Add(new ApproachModel
                    {
                        ApproachId = approachNode.Properties["approachId"]
                            .As<string>(),

                        Date = approachNode.Properties["date"]
                            .As<string>(),

                        EpochDateCloseApproach = Convert.ToInt64(
                            approachNode.Properties["epochDateCloseApproach"]),

                        MissDistance = Convert.ToDouble(
                            approachNode.Properties["missDistance"]),

                        RelativeVelocityKps = Convert.ToDouble(
                            approachNode.Properties["relativeVelocityKps"]),

                        OrbitingBody = approachNode.Properties["orbitingBody"]
                            .As<string>()
                    });
                }

                asteroids.Add(asteroid);
            }

            return asteroids;
        });

        return result;
    }

    // Vracanje jednog asteroida po id-u.
    public async Task<AsteroidModel?> GetAsteroidByIdAsync(string id)
    {
        await using var session = _driver.AsyncSession();

        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync(
                """
                MATCH (a:Asteroid {id: $id})
                OPTIONAL MATCH (a)-[:HAS_APPROACH]->(p:Approach)

                RETURN a, collect(p) AS approaches
                """,
                new { id });

            var records = await queryResult.ToListAsync();

            // Ako asteroid ne postoji, vracamo null!
            if (records.Count == 0)
                return null;

            var record = records[0];

            // Preuzimamo podatke o asteroidu
            var asteroidNode = record["a"].As<INode>();

            // Pruzimamo sve njegove prolaske
            var approachNodes = record["approaches"].As<List<INode>>();

            var asteroid = new AsteroidModel
            {
                Id = asteroidNode.Properties["id"].As<string>(),
                Name = asteroidNode.Properties["name"].As<string>(),

                DiameterMinKm = Convert.ToDouble(
                    asteroidNode.Properties["diameterMinKm"]),

                DiameterMaxKm = Convert.ToDouble(
                    asteroidNode.Properties["diameterMaxKm"]),

                AbsoluteMagnitude = Convert.ToDouble(
                    asteroidNode.Properties["absoluteMagnitude"]),

                IsHazardous = Convert.ToBoolean(
                    asteroidNode.Properties["isHazardous"])
            };

            // Prolazimo kroz sve prilaske i dodajemo ih u listu.
            foreach (var approachNode in approachNodes)
            {
                if (approachNode == null)
                    continue;

                asteroid.Approaches.Add(new ApproachModel
                {
                    ApproachId = approachNode.Properties["approachId"]
                        .As<string>(),

                    Date = approachNode.Properties["date"]
                        .As<string>(),

                    EpochDateCloseApproach = Convert.ToInt64(
                        approachNode.Properties["epochDateCloseApproach"]),

                    MissDistance = Convert.ToDouble(
                        approachNode.Properties["missDistance"]),

                    RelativeVelocityKps = Convert.ToDouble(
                        approachNode.Properties["relativeVelocityKps"]),

                    OrbitingBody = approachNode.Properties["orbitingBody"]
                        .As<string>()
                });
            }

            return asteroid;
        });

        return result;
    }

    // Vraca numericku vrednost ili null ako ne postoji.
    private static double? GetNullableDouble(
        IReadOnlyDictionary<string, object> properties,
        string key)
    {
        if (!properties.TryGetValue(key, out var value) || value == null)
            return null;

        return Convert.ToDouble(value);
    }

    // Vraca sve asteroide koji imaju izracunatu slicnost
    // sa asteroidom, kao i same vrednosti slicnosti
    public async Task<List<AsteroidSimilarityModel>> GetSimilaritiesAsteroidAsync(string id)
    {
        await using var session = _driver.AsyncSession();

        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync(
             """
            MATCH (a:Asteroid {id: $id})-[r:SIMILAR_TO]-(b:Asteroid)

            RETURN a.id AS firstId,
                   b.id AS secondId,
                   r AS similarity
            """,
             new { id });

            var records = await queryResult.ToListAsync();

            var similarities = new List<AsteroidSimilarityModel>();

            foreach (var record in records)
            {
                var similarity = record["similarity"].As<IRelationship>();

                similarities.Add(new AsteroidSimilarityModel
                {
                    FirstAsteroidId = record["firstId"].As<string>(),
                    SecondAsteroidId = record["secondId"].As<string>(),

                    OverallSimilarity = Convert.ToDouble(
                        similarity.Properties["overallSimilarity"]),

                    DiameterSimilarity = GetNullableDouble(
                        similarity.Properties, "diameterSimilarity"),

                    AbsoluteMagnitudeSimilarity = GetNullableDouble(
                        similarity.Properties, "absoluteMagnitudeSimilarity"),

                    HazardStatusSimilarity = GetNullableDouble(
                        similarity.Properties, "hazardStatusSimilarity"),

                    VelocitySimilarity = GetNullableDouble(
                        similarity.Properties, "velocitySimilarity"),

                    MissDistanceSimilarity = GetNullableDouble(
                        similarity.Properties, "missDistanceSimilarity")
                });
            }

            return similarities;
        });

        return result;
    }

    // Vracamo sve podatke o tome koji asteroid je slican drugom
    // Odnosno sve relacije slicnosti iz baze!
    public async Task<List<AsteroidSimilarityModel>> GetAllSimilaritiesAsync()
    {
        await using var session = _driver.AsyncSession();

        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync
            (
                """
                MATCH (a:Asteroid)-[r:SIMILAR_TO]->(b:Asteroid)

                RETURN a.id AS firstId,
                       b.id AS secondId,
                       r AS similarity
                """
            );

            var records = await queryResult.ToListAsync();

            var similarities = new List<AsteroidSimilarityModel>();

            foreach (var record in records)
            {
                // Pristupamo svojstvima
                var similarity = record["similarity"].As<IRelationship>();

                similarities.Add(new AsteroidSimilarityModel
                {
                    FirstAsteroidId = record["firstId"].As<string>(),
                    SecondAsteroidId = record["secondId"].As<string>(),

                    OverallSimilarity = Convert.ToDouble(
                        similarity.Properties["overallSimilarity"]),

                    DiameterSimilarity = GetNullableDouble(
                        similarity.Properties, "diameterSimilarity"),

                    AbsoluteMagnitudeSimilarity = GetNullableDouble(
                        similarity.Properties, "absoluteMagnitudeSimilarity"),

                    HazardStatusSimilarity = GetNullableDouble(
                        similarity.Properties, "hazardStatusSimilarity"),

                    VelocitySimilarity = GetNullableDouble(
                        similarity.Properties, "velocitySimilarity"),

                    MissDistanceSimilarity = GetNullableDouble(
                        similarity.Properties, "missDistanceSimilarity")
                });
            }

            return similarities;
        });

        return result;
    }


    // Pretraga asteroida po imenu:
    public async Task<List<AsteroidModel>> SearchAsteroidsByNameAsync(string name)
    {
        await using var session = _driver.AsyncSession();

        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync(
                """
                    MATCH (a:Asteroid)
                    WHERE toLower(a.name) CONTAINS toLower($name)

                    OPTIONAL MATCH (a)-[:HAS_APPROACH]->(p:Approach)

                    RETURN a, collect(p) as approaches
                """,
                new { name });

            var records = await queryResult.ToListAsync();

            var asteroids = new List<AsteroidModel>();

            foreach (var record in records)
            {
                var asteroidNode = record["a"].As<INode>();
                var approachNodes = record["approaches"].As<List<INode>>();

                var asteroid = new AsteroidModel
                {
                    Id = asteroidNode.Properties["id"].As<string>(),
                    Name = asteroidNode.Properties["name"].As<string>(),

                    DiameterMinKm = Convert.ToDouble(
                        asteroidNode.Properties["diameterMinKm"]),

                    DiameterMaxKm = Convert.ToDouble(
                        asteroidNode.Properties["diameterMaxKm"]),

                    AbsoluteMagnitude = Convert.ToDouble(
                        asteroidNode.Properties["absoluteMagnitude"]),

                    IsHazardous = Convert.ToBoolean(
                        asteroidNode.Properties["isHazardous"])
                };

                foreach (var approachNode in approachNodes)
                {
                    if (approachNode == null)
                        continue;

                    asteroid.Approaches.Add(new ApproachModel
                    {
                        ApproachId = approachNode.Properties["approachId"].As<string>(),
                        Date = approachNode.Properties["date"].As<string>(),

                        EpochDateCloseApproach = Convert.ToInt64(
                            approachNode.Properties["epochDateCloseApproach"]),

                        MissDistance = Convert.ToDouble(
                            approachNode.Properties["missDistance"]),

                        RelativeVelocityKps = Convert.ToDouble(
                            approachNode.Properties["relativeVelocityKps"]),

                        OrbitingBody = approachNode.Properties["orbitingBody"].As<string>()
                    });
                }

                asteroids.Add(asteroid);
            }

            return asteroids;
        });

        return result;
    }

    // Vracanje slicnih asteroida po nekom kriterijumu
    // (AsteroidSimilarityModel), za sva asteroida kazemo da su
    // slicna po nekom kriterijumu ako je slicnost >= 50 % (ili da
    // stavimo 75%)
    public async Task<List<AsteroidSimilarityModel>> GetSimilarAsteroidsAsync(string id, string criterion, double minSimilarity)
    {
        await using var session = _driver.AsyncSession();

        string property = criterion.ToLower() switch
        {
            "diameter" => "diameterSimilarity",
            "magnitude" => "absoluteMagnitudeSimilarity",
            "hazard" => "hazardStatusSimilarity",
            "velocity" => "velocitySimilarity",
            "missdistance" => "missDistanceSimilarity",
            _ => throw new ArgumentException("Nepoznat kriterijum slicnosti")
        };

        var result = await session.ExecuteReadAsync(async tx =>
        {
            var queryResult = await tx.RunAsync(
                $$"""
                MATCH (a:Asteroid {id: $id})-[r:SIMILAR_TO]-(b:Asteroid)
                WHERE r.{{property}} IS NOT NULL
                    AND r.{{property}} >= $minSimilarity
                RETURN a.id AS firstId,
                       b.id as secondId,
                       r AS similarity
                ORDER BY r.{{property}} DESC
                """,
                new { id, minSimilarity });

            var records = await queryResult.ToListAsync();
            var similarities = new List<AsteroidSimilarityModel>();

            foreach (var record in records)
            {
                var relationship = record["similarity"].As<IRelationship>();

                similarities.Add(new AsteroidSimilarityModel
                {
                    FirstAsteroidId = record["firstId"].As<string>(),
                    SecondAsteroidId = record["secondId"].As<string>(),
                    OverallSimilarity = Convert.ToDouble(
                        relationship.Properties["overallSimilarity"]),
                    DiameterSimilarity = relationship.Properties.ContainsKey("diameterSimilarity")
                        ? Convert.ToDouble(relationship.Properties["diameterSimilarity"]) : null,
                    AbsoluteMagnitudeSimilarity = relationship.Properties.ContainsKey("absoluteMagnitudeSimilarity")
                        ? Convert.ToDouble(relationship.Properties["absoluteMagnitudeSimilarity"]) : null,
                    HazardStatusSimilarity = relationship.Properties.ContainsKey("hazardStatusSimilarity")
                        ? Convert.ToDouble(relationship.Properties["hazardStatusSimilarity"]) : null,
                    VelocitySimilarity = relationship.Properties.ContainsKey("velocitySimilarity")
                        ? Convert.ToDouble(relationship.Properties["velocitySimilarity"]) : null,
                    MissDistanceSimilarity = relationship.Properties.ContainsKey("missDistanceSimilarity")
                        ? Convert.ToDouble(relationship.Properties["missDistanceSimilarity"]) : null
                });
            }

            return similarities;
        });

        return result;
    }

    // Brisanje asteroida!
    // Brise prilaske koji su prosli ili su za vise od 7 dana,
    // a zatim i asteroide koji nemaju nijedan preostali prilazak.
    public async Task<CleanupResult> DeleteExpiredAsteroidsAsync()
    {
        await using var session = _driver.AsyncSession();

        return await session.ExecuteWriteAsync(async tx =>
        {
            DateTime today = DateTime.UtcNow.Date;

            long currentTimestamp =
                new DateTimeOffset(today).ToUnixTimeMilliseconds();

            long maxTimestamp =
                DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeMilliseconds();

            // 1. Brisemo prilaske koji su prosli ili su za vise od 7 dana.
            var approachResult = await tx.RunAsync(
                """
                MATCH (a:Asteroid)-[r:HAS_APPROACH]->(p:Approach)
                WHERE p.epochDateCloseApproach < $currentTimestamp
                OR p.epochDateCloseApproach > $maxTimestamp

                WITH a, p, r
                DELETE r, p

                RETURN count(p) AS deletedApproaches
                """,
                new
                {
                    currentTimestamp,
                    maxTimestamp
                });

            var approachRecord = await approachResult.SingleAsync();

            int deletedApproaches =
                Convert.ToInt32(approachRecord["deletedApproaches"]);

            // 2. Brisemo asteroide koji vise nemaju nijedan prilazak.
            // DETACH DELETE uklanja i sve njihove SIMILAR_TO relacije.
            var asteroidResult = await tx.RunAsync(
                """
                MATCH (a:Asteroid)
                WHERE NOT EXISTS {
                    MATCH (a)-[:HAS_APPROACH]->(:Approach)
                }

                WITH collect(a) AS expiredAsteroids
                WITH expiredAsteroids, [a IN expiredAsteroids | a.id] AS deletedIds

                FOREACH (a IN expiredAsteroids |
                    DETACH DELETE a
                )

                RETURN size(expiredAsteroids) AS deletedAsteroids, deletedIds
                """);

            var asteroidRecord = await asteroidResult.SingleAsync();

            int deletedAsteroids =
                Convert.ToInt32(asteroidRecord["deletedAsteroids"]);

            var deletedAsteroidIds = asteroidRecord["deletedIds"]
                .As<List<object>>()
                .Where(x => x != null)
                .Select(x => x.ToString()!)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            return new CleanupResult
            {
                DeletedApproaches = deletedApproaches,
                DeletedAsteroids = deletedAsteroids,
                DeletedAsteroidIds = deletedAsteroidIds
            };
        });
    }

    // Koristimo je da nam vrati grupu asteroida i njihovih prilazaka
    // da bi smo to iskoristili prilikom procene koji asteroid je nov, a
    // koji azuriran.
    public async Task<List<AsteroidModel>> GetAsteroidsByIdsAsync(List<string> ids)
    {
        if (ids is null || ids.Count == 0)
            return new List<AsteroidModel>();

        await using var session = _driver.AsyncSession();

        return await session.ExecuteReadAsync(async tx =>
        {
            var result = await tx.RunAsync(
                """
                MATCH (a:Asteroid)
                WHERE a.id IN $ids
                OPTIONAL MATCH (a)-[:HAS_APPROACH]->(p:Approach)
                RETURN a, collect(p) AS approaches
                """,
                new { ids });

            var records = await result.ToListAsync();
            var asteroids = new List<AsteroidModel>();

            foreach (var record in records)
            {
                var node = record["a"].As<INode>();

                var asteroid = new AsteroidModel
                {
                    Id = node.Properties["id"].As<string>(),
                    Name = node.Properties["name"].As<string>(),
                    DiameterMinKm = Convert.ToDouble(node.Properties["diameterMinKm"]),
                    DiameterMaxKm = Convert.ToDouble(node.Properties["diameterMaxKm"]),
                    AbsoluteMagnitude = Convert.ToDouble(node.Properties["absoluteMagnitude"]),
                    IsHazardous = Convert.ToBoolean(node.Properties["isHazardous"])
                };

                foreach (var p in record["approaches"].As<List<INode>>())
                {
                    if (p == null)
                        continue;

                    asteroid.Approaches.Add(new ApproachModel
                    {
                        ApproachId = p.Properties["approachId"].As<string>(),
                        Date = p.Properties["date"].As<string>(),
                        EpochDateCloseApproach = Convert.ToInt64(p.Properties["epochDateCloseApproach"]),
                        MissDistance = Convert.ToDouble(p.Properties["missDistance"]),
                        RelativeVelocityKps = Convert.ToDouble(p.Properties["relativeVelocityKps"]),
                        OrbitingBody = p.Properties["orbitingBody"].As<string>()
                    });
                }

                asteroids.Add(asteroid);
            }

            return asteroids;
        });
    }

    // Brise sve SIMILAR_TO relacije povezane sa prosleđenim ID-jevima asteroida
    // (u oba smera, da ne ostanu zastarele ili siroce relacije).
    public async Task DeleteSimilaritiesForAsteroidsAsync(
        IEnumerable<string> asteroidIds)
    {
        var distinctIds = asteroidIds?
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (distinctIds is null || distinctIds.Count == 0)
            return;

        await using var session = _driver.AsyncSession();

        await session.ExecuteWriteAsync(async tx =>
        {
            var result = await tx.RunAsync(
                """
                UNWIND $ids AS id
                MATCH (a:Asteroid {id: id})-[r:SIMILAR_TO]-()
                DELETE r
                """,
                new { ids = distinctIds });

            await result.ConsumeAsync();
        });
    }
}
