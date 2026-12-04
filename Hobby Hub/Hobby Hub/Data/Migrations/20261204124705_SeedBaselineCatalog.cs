using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedBaselineCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "CategoryId", "Slug", "Name", "IconKey", "TintColor", "SortOrder", "IsActive" },
                values: new object[,]
                {
                    { 1, "creative", "Creative", "🎨", "#FBE3DA", 0, true },
                    { 2, "musicDance", "Music & Dance", "🎸", "#FCE9D9", 1, true },
                    { 3, "outdoorAdventure", "Outdoor & Adventure", "🥾", "#E6EEE2", 2, true },
                    { 4, "sportsFitness", "Sports & Fitness", "⚽", "#FCE9D9", 3, true },
                    { 5, "foodHome", "Food & Home", "🍳", "#FBE3DA", 4, true },
                    { 6, "gamesMind", "Games & Mind", "♟️", "#E6EEE2", 5, true }
                });

            migrationBuilder.InsertData(
                table: "Hobbies",
                columns: new[] { "HobbyId", "CategoryId", "Slug", "Name", "Definition", "StarterStep", "StartingRequirements", "IconKey", "CanStartAtHome", "NeedsOtherPeople", "IsCompetitive", "NeedsLongFirstSession", "SupportsRegularPractice", "SupportsOccasionalPractice", "SupportsOutingPractice", "IsActive" },
                values: new object[,]
                {
                    { 1, 1, "drawing", "Drawing", "Create images with lines, shapes and shading on paper or another surface.", "Try sketching an object with a pencil and paper you already have.", "Pencil and paper for the proposed first try.", "✏️", true, false, false, false, true, true, false, true },
                    { 2, 1, "calligraphy", "Calligraphy", "Explore the shape and arrangement of letters through a chosen lettering or calligraphy style.", "Try one letter with an introductory demonstration.", "A writing tool and paper suited to the chosen style.", "🖋️", true, false, false, false, true, true, false, true },
                    { 3, 1, "photography", "Photography", "Capture scenes and tell visual stories by choosing your subject, framing and light.", "Try framing the same subject in different ways with an available phone.", "Access to a phone camera or another camera.", "📷", true, false, false, false, true, true, true, true },
                    { 4, 1, "pottery", "Pottery", "Shape clay into objects by hand or with a wheel; fired pottery needs a suitable kiln.", "Look for a hand-building session and check what firing and materials are included.", "Clay, tools and, for fired pieces, access to a suitable kiln.", "🏺", false, false, false, true, false, true, false, true },
                    { 5, 1, "crochet", "Crochet", "Make fabric or objects by forming yarn into stitches with a hook.", "Try a short chain of stitches with a suitable hook and yarn.", "A suitable hook and yarn.", "🧶", true, false, false, false, true, true, false, true },
                    { 6, 1, "tatreez", "Tatreez", "Create decorative stitched patterns on fabric, including Palestinian embroidery traditions.", "Try a few stitches from a small motif on suitable fabric.", "Needle, thread and suitable fabric.", "🪡", true, false, false, false, true, true, false, true },
                    { 7, 1, "accessoriesHandicrafts", "Beaded accessories", "Design and assemble accessories using beads and suitable cord or findings.", "Try designing a simple beaded bracelet.", "Beads, cord and any tools needed for the design.", "📿", true, false, false, false, true, true, false, true },
                    { 8, 2, "guitar", "Guitar", "Create music with a stringed instrument, from individual notes to chords.", "Explore a taster lesson with an instrument you can access.", "Access to a guitar and an appropriate place to practise.", "🎸", true, false, false, false, true, true, false, true },
                    { 9, 2, "oud", "Oud", "Explore melodies on a fretless, plucked string instrument used in Arabic music and other traditions.", "Explore an introductory lesson with an available instrument.", "Access to an oud and an appropriate place to practise.", "🪕", true, false, false, false, true, true, false, true },
                    { 10, 2, "singing", "Singing", "Make music with your voice, privately or with others; performing for an audience is optional.", "Explore an introductory singing session suited to your experience.", "A comfortable place to practise and suitable guidance if wanted.", "🎤", true, false, false, false, true, true, false, true },
                    { 11, 2, "piano", "Piano", "Explore melodies and chords using a keyboard instrument.", "Try a short introduction on an instrument at home or at a centre.", "Access to an appropriate keyboard instrument.", "🎹", true, false, false, false, true, true, false, true },
                    { 12, 2, "dabke", "Dabke", "Learn rhythmic steps associated with a traditional group dance.", "Explore an introductory step sequence in a beginner workshop.", "A suitable space and the workshop participation requirements.", "🕺", false, true, false, false, true, true, false, true },
                    { 13, 2, "modernDance", "Freestyle dance", "Explore your own movements to music rather than committing to a particular formal dance style.", "Try a clearly described introductory creative movement session.", "A suitable space and a clearly described session.", "💃", true, false, false, false, true, true, false, true },
                    { 14, 3, "hiking", "Hiking", "Explore outdoor routes on foot; routes differ in terrain, duration and difficulty.", "Look for a route whose duration, terrain and difficulty are clearly described.", "A suitable route, equipment, travel and provider requirements.", "🥾", false, false, false, true, false, true, true, true },
                    { 15, 3, "camping", "Camping", "Spend time at a campsite, potentially including an overnight stay and planning your equipment.", "Explore an organised experience and check overnight arrangements and facilities.", "A campsite, facilities, equipment and travel arrangements.", "🏕️", false, false, false, true, false, false, true, true },
                    { 16, 3, "snorkeling", "Snorkeling", "Observe the underwater environment from the surface using appropriate snorkeling equipment.", "Check an introductory experience with a suitable provider and clear participation requirements.", "A suitable location, equipment, supervision and provider requirements.", "🤿", false, false, false, true, false, false, true, true },
                    { 17, 3, "windsurfing", "Windsurfing", "Learn to control a board and sail on the water through suitable instruction.", "Explore beginner instruction with a suitable provider and equipment.", "A suitable centre, equipment, instruction and participation requirements.", "🏄", false, false, false, true, false, true, true, true },
                    { 18, 3, "cycling", "Cycling", "Ride a bicycle for exploration, recreation or physical activity on a suitable route.", "Choose between basic riding instruction and a ride suited to your experience.", "A bicycle, suitable route and appropriate equipment.", "🚴", false, false, false, false, true, true, true, true },
                    { 19, 4, "football", "Football", "Learn ball skills and take part in a team game; a skills lesson differs from a match.", "Choose between a beginner skills session and a clearly described game.", "A suitable place, participants and equipment.", "⚽", false, true, true, false, true, true, false, true },
                    { 20, 4, "running", "Running", "Explore running as a repeated physical activity at an appropriate starting level.", "Explore a suitable introductory activity; the quiz does not prescribe a training plan.", "A suitable place and an appropriate starting approach.", "🏃", false, false, false, false, true, true, false, true },
                    { 21, 4, "swimming", "Swimming", "Learn or practise moving through water; beginner instruction differs from training for existing swimmers.", "Choose beginner instruction or an appropriate practice session according to your experience.", "Pool access and a session suited to your swimming experience.", "🏊", false, false, false, false, true, true, false, true },
                    { 22, 4, "tennis", "Tennis", "Learn a racket sport that offers singles and doubles play.", "Explore a taster lesson and check equipment requirements.", "Access to a tennis court, a racket and balls; check whether the lesson supplies equipment and a playing partner.", "🎾", false, true, true, false, true, true, false, true },
                    { 23, 4, "padel", "Padel", "Explore a racket sport commonly played in pairs, with court walls forming part of play.", "Explore a taster session and check equipment and how partners are arranged.", "Access to a padel court, a racket and balls, plus other players or an instructor-arranged group.", "🏓", false, true, true, false, true, true, false, true },
                    { 24, 5, "cooking", "Cooking", "Prepare dishes by working with ingredients and cooking techniques.", "Try a recipe that fits your available tools and kitchen.", "Ingredients and tools or appliances required by the recipe.", "🥘", true, false, false, false, true, true, false, true },
                    { 25, 5, "bakingDesserts", "Baking & Desserts", "Explore making baked goods or desserts; the tools depend on the recipe and not every dessert needs an oven.", "Choose a recipe or workshop whose equipment you can access.", "Ingredients and tools or appliances required by the recipe.", "🧁", true, false, false, true, false, true, false, true },
                    { 26, 5, "homeGardening", "Home Gardening", "Grow and care for plants in a space with suitable light and conditions.", "Choose a plant for your actual light, space and ability to care for it.", "Suitable space, light, growing materials and repeated care.", "🪴", true, false, false, false, true, false, false, true },
                    { 27, 5, "coffeeBrewing", "Coffee Brewing", "Explore preparing coffee and how the method changes the result; equipment depends on the method.", "Explore a preparation method using tools you can access.", "Coffee and any tools or consumables required by the chosen method.", "☕", true, false, false, false, true, true, false, true },
                    { 28, 6, "chess", "Chess", "Explore a two-player strategy game where players choose moves without dice.", "Learn the basic rules and try a short practice game.", "A board or suitable digital alternative and someone to play with.", "♟️", true, true, true, false, true, true, false, true },
                    { 29, 6, "tawleh", "Tawleh", "Explore a two-player board game combining move choices with dice.", "Explore the rules and a practice game; the game is competitive.", "A board or suitable digital alternative and another player.", "🎲", true, true, true, false, true, true, false, true },
                    { 30, 6, "reading", "Reading", "Explore stories, ideas or information through reading material that interests you.", "Choose a subject that interests you and reading material you can access lawfully.", "Reading material you can access lawfully.", "📚", true, false, false, false, true, true, false, true },
                    { 31, 6, "groupBoardGames", "Group Board Games", "Try a specific tabletop game with other people; games may be cooperative or competitive.", "Explore a named game whose cooperative or competitive format is explained.", "Access to a specific game and participants, or an organised session.", "🎲", true, true, false, false, false, true, false, true }
                });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData("Hobbies", "HobbyId", new object[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });
            migrationBuilder.DeleteData("Categories", "CategoryId", new object[] { 1, 2, 3, 4, 5, 6 });

        }
    }
}
