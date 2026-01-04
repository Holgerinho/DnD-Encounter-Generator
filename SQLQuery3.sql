SELECT
    m.Id,
    m.Name,
    m.XP,
    COALESCE(t.Types, '')        AS Types,
    COALESCE(e.Environments, '') AS Environments
FROM Monsters m
OUTER APPLY (
    SELECT STRING_AGG(mt.Name, ', ') WITHIN GROUP (ORDER BY mt.Name) AS Types
    FROM MonsterTypeJTs mtjt
    JOIN MonsterTypeTags mt ON mt.Id = mtjt.MonsterTypeTagId
    WHERE mtjt.MonsterId = m.Id
) t
OUTER APPLY (
    SELECT STRING_AGG(et.Name, ', ') WITHIN GROUP (ORDER BY et.Name) AS Environments
    FROM MonsterEnvironmentJTs mejt
    JOIN EnvironmentTags et ON et.Id = mejt.EnvironmentTagId
    WHERE mejt.MonsterId = m.Id
) e
ORDER BY m.Id;
