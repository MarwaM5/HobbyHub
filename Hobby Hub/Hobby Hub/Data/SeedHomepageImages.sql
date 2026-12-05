-- Run after the baseline catalog has been seeded.
-- An image already assigned by an admin takes precedence.
SET NOCOUNT ON;
SET XACT_ABORT ON;

UPDATE hobby
SET HomeImagePath = images.ImagePath
FROM dbo.Hobbies AS hobby
INNER JOIN (VALUES
    (N'bakingDesserts', N'/animation/assets/featured-bakingdesserts.jpg'),
    (N'accessoriesHandicrafts', N'/animation/assets/featured-accessorieshandicrafts.jpg'),
    (N'coffeeBrewing', N'/animation/assets/featured-coffeebrewing.jpg'),
    (N'calligraphy', N'/animation/assets/featured-calligraphy.jpg'),
    (N'camping', N'/animation/assets/featured-camping.jpg'),
    (N'chess', N'/animation/assets/featured-chess.jpg'),
    (N'cooking', N'/animation/assets/featured-cooking.jpg'),
    (N'crochet', N'/animation/assets/featured-crochet.jpg'),
    (N'cycling', N'/animation/assets/featured-cycling.jpg'),
    (N'dabke', N'/animation/assets/featured-dabke.jpg'),
    (N'football', N'/animation/assets/featured-football.jpg'),
    (N'modernDance', N'/animation/assets/featured-moderndance.jpg'),
    (N'groupBoardGames', N'/animation/assets/featured-groupboardgames.jpg'),
    (N'guitar', N'/animation/assets/featured-guitar.jpg'),
    (N'hiking', N'/animation/assets/featured-hiking.jpg'),
    (N'homeGardening', N'/animation/assets/featured-homegardening.jpg'),
    (N'oud', N'/animation/assets/featured-oud.jpg'),
    (N'padel', N'/animation/assets/featured-padel.jpg'),
    (N'piano', N'/animation/assets/featured-piano.jpg'),
    (N'reading', N'/animation/assets/featured-reading.jpg'),
    (N'running', N'/animation/assets/featured-running.jpg'),
    (N'singing', N'/animation/assets/featured-singing.jpg'),
    (N'snorkeling', N'/animation/assets/featured-snorkeling.jpg'),
    (N'swimming', N'/animation/assets/featured-swimming.jpg'),
    (N'tatreez', N'/animation/assets/featured-tatreez.jpg'),
    (N'tawleh', N'/animation/assets/featured-tawleh.jpg'),
    (N'tennis', N'/animation/assets/featured-tennis.jpg'),
    (N'windsurfing', N'/animation/assets/featured-windsurfing.jpg'),
    (N'drawing', N'/animation/assets/featured-watercolor.webp'),
    (N'pottery', N'/animation/assets/featured-pottery.jpg'),
    (N'photography', N'/animation/assets/featured-photography.webp')
) AS images(Slug, ImagePath) ON images.Slug = hobby.Slug
WHERE NULLIF(hobby.HomeImagePath, N'') IS NULL;
