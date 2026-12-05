-- Replace the baseline rating options with one explicit choice per hobby.
SET XACT_ABORT ON;
DECLARE @Prompts TABLE (Code varchar(40) PRIMARY KEY, Prompt nvarchar(1000));
INSERT @Prompts VALUES
    (N'I01', N'Which pen-and-paper activities would you like to try?'),
    (N'I02', N'Which crafts would you like to try?'),
    (N'I03', N'Would you like to try making something with clay?'),
    (N'I04', N'Which instruments would you like to try?'),
    (N'I17', N'Would you like to try singing?'),
    (N'I05', N'Which kinds of dance would you like to try?'),
    (N'I06', N'Which outdoor experiences would you like to try?'),
    (N'I07', N'Which water activities would you like to try?'),
    (N'I08', N'Which ways of exercising outdoors would you like to try?'),
    (N'I09', N'Would you like to try a team sport like football?'),
    (N'I10', N'Which racket games would you like to try?'),
    (N'I11', N'Which things would you like to make in the kitchen?'),
    (N'I12', N'Would you like to try growing plants at home?'),
    (N'I13', N'Would you like to try brewing coffee in a new way?'),
    (N'I14', N'Which tabletop games would you like to try?'),
    (N'I15', N'Would you like to spend time reading for fun?'),
    (N'I16', N'Would you like to try photography?');
DECLARE @Activities TABLE (Slug nvarchar(80) PRIMARY KEY, Label nvarchar(300));
INSERT @Activities VALUES
    (N'drawing', N'Sketch the outlines and shadows of an object in front of you'),
    (N'calligraphy', N'Practice shaping a short word with decorative pen strokes'),
    (N'crochet', N'Loop yarn with a hook to make a small square'),
    (N'tatreez', N'Build a traditional geometric pattern one cross-stitch at a time'),
    (N'accessoriesHandicrafts', N'Choose colors and thread beads to make a bracelet'),
    (N'pottery', N'Shape soft clay with your hands to make a small bowl'),
    (N'guitar', N'Strum a few chords on a guitar to accompany a song'),
    (N'oud', N'Pick out a melody on the strings of an oud, a pear-shaped instrument'),
    (N'piano', N'Use piano keys to learn a short tune one phrase at a time'),
    (N'singing', N'Learn a verse and practice singing it in tune'),
    (N'dabke', N'Join hands in a line and learn synchronized dabke steps'),
    (N'modernDance', N'Make up your own dance moves to a favorite song'),
    (N'hiking', N'Walk along a trail and explore new scenery on foot'),
    (N'camping', N'Pitch a tent and spend time outdoors at a campsite'),
    (N'snorkeling', N'Float at the surface and observe underwater life through a mask'),
    (N'windsurfing', N'Balance on a board while steering a sail across the water'),
    (N'swimming', N'Practice a swimming stroke or swim a few lengths of a pool'),
    (N'cycling', N'Pedal a short route and build up your cycling distance'),
    (N'running', N'Alternate jogging and walking on a short route'),
    (N'football', N'Pass a ball with teammates and work together to score a goal'),
    (N'tennis', N'Return a bouncing ball across a net and aim for open space'),
    (N'padel', N'Play a racket rally with a partner and return the ball after a wall bounce'),
    (N'cooking', N'Prepare a meal and adjust the seasoning as you taste it'),
    (N'bakingDesserts', N'Measure and mix ingredients, then bake a dessert'),
    (N'homeGardening', N'Plant a seedling and learn when to water it'),
    (N'coffeeBrewing', N'Change one step in brewing coffee and compare the flavor'),
    (N'chess', N'Study a board position and plan how to trap the opposing king'),
    (N'tawleh', N'Roll dice and choose how to move your checkers around a tawleh board'),
    (N'groupBoardGames', N'Learn a new board game and solve challenges or compete with friends'),
    (N'reading', N'Settle in with a book and follow a story or explore a topic'),
    (N'photography', N'Photograph the same scene from different angles and compare the light');

DECLARE @Choices TABLE (QuestionId int, HobbyId int, Code varchar(40), Label nvarchar(300));
INSERT @Choices
SELECT DISTINCT question.QuestionId, hobby.HobbyId, hobby.Slug, activity.Label
FROM dbo.DiscoveryQuestions question
JOIN @Prompts prompt ON prompt.Code = question.QuestionCode
JOIN dbo.DiscoveryOptions opt ON opt.QuestionId = question.QuestionId AND opt.OptionCode = '4'
JOIN dbo.DiscoveryOptionHobbies evidence ON evidence.OptionId = opt.OptionId
JOIN dbo.Hobbies hobby ON hobby.HobbyId = evidence.HobbyId
JOIN @Activities activity ON activity.Slug = hobby.Slug
WHERE question.QuestionType = 'Rating';

UPDATE question
SET QuestionType = 'Multi', Prompt = prompt.Prompt
FROM dbo.DiscoveryQuestions question
JOIN @Prompts prompt ON prompt.Code = question.QuestionCode
WHERE EXISTS (SELECT 1 FROM @Choices choice WHERE choice.QuestionId = question.QuestionId);

DELETE evidence
FROM dbo.DiscoveryOptionHobbies evidence
JOIN dbo.DiscoveryOptions opt ON opt.OptionId = evidence.OptionId
WHERE opt.OptionCode IN ('0', '2', '4', 'unknown')
    AND EXISTS (SELECT 1 FROM @Choices choice WHERE choice.QuestionId = opt.QuestionId);

DELETE opt FROM dbo.DiscoveryOptions opt
WHERE opt.OptionCode IN ('0', '2', '4', 'unknown')
    AND EXISTS (SELECT 1 FROM @Choices choice WHERE choice.QuestionId = opt.QuestionId);

INSERT dbo.DiscoveryOptions (QuestionId, OptionCode, Label, IsExclusive, SortOrder, Meaning)
SELECT QuestionId, Code, Label, 0, ROW_NUMBER() OVER (PARTITION BY QuestionId ORDER BY HobbyId), 'Positive'
FROM @Choices;

INSERT dbo.DiscoveryOptions (QuestionId, OptionCode, Label, IsExclusive, SortOrder, Meaning)
SELECT DISTINCT QuestionId, 'none', N'None of these appeal to me', 1, 100, 'Negative' FROM @Choices
UNION ALL
SELECT DISTINCT QuestionId, 'unknown', N'Not sure yet', 1, 101, 'Unknown' FROM @Choices;

INSERT dbo.DiscoveryOptionHobbies (OptionId, HobbyId)
SELECT opt.OptionId, choice.HobbyId
FROM @Choices choice
JOIN dbo.DiscoveryOptions opt ON opt.QuestionId = choice.QuestionId AND opt.OptionCode = choice.Code;
