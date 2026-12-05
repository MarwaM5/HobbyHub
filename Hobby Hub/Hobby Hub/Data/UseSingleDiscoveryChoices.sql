-- Keep option identifiers and their hobby links while clarifying single-activity prompts.
DECLARE @SingleQuestions TABLE (QuestionId int PRIMARY KEY);
UPDATE question SET QuestionType = 'Single', Prompt = seed.Prompt
OUTPUT inserted.QuestionId INTO @SingleQuestions
FROM dbo.DiscoveryQuestions question
JOIN (VALUES
    ('I03', N'Would you like to shape soft clay with your hands to make a small bowl?'),
    ('I17', N'Would you like to learn a verse and practice singing it in tune?'),
    ('I09', N'Would you like to pass a ball with teammates and work together to score a goal?'),
    ('I12', N'Would you like to plant a seedling and learn when to water it?'),
    ('I13', N'Would you like to change one step in brewing coffee and compare the flavor?'),
    ('I15', N'Would you like to settle in with a book and follow a story or explore a topic?'),
    ('I16', N'Would you like to photograph the same scene from different angles and compare the light?')
) seed(Code, Prompt) ON seed.Code = question.QuestionCode
WHERE question.QuestionType = 'Multi'
    AND (SELECT COUNT(*) FROM dbo.DiscoveryOptions opt
         WHERE opt.QuestionId = question.QuestionId AND opt.Meaning = 'Positive') = 1;

UPDATE opt SET Label = CASE opt.Meaning
    WHEN 'Positive' THEN N'Yes, I’d like to try it'
    WHEN 'Negative' THEN N'No, it doesn’t appeal to me'
    WHEN 'Unknown' THEN N'I’m not sure yet'
    ELSE opt.Label END,
    IsExclusive = 0
FROM dbo.DiscoveryOptions opt
JOIN @SingleQuestions question ON opt.QuestionId = question.QuestionId;
