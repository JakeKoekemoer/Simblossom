using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Domain.Story;
using Simblossom.Domain.Village;

namespace Simblossom.Domain.Tests.Village;

public class FriendshipServiceTests
{
    private static readonly GameContent Content = TestContent.Real;
    private static readonly ResidentDef Shopkeeper = Content.Resident("shopkeeper");
    private static readonly GameDate Monday = new(1, Season.Spring, 2);

    [Fact]
    public void TheNineResidents_AreLoaded_ByRole()
    {
        Assert.Equal(
            ["cafe_owner", "care_worker", "chef", "delivery_driver", "foreman", "market_regular", "neighbouring_grower", "school_cook", "shopkeeper"],
            Content.Residents.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("Runs the general store and hears everything first.", Shopkeeper.About);
        Assert.Equal((Season.Spring, 15), (Content.Resident("cafe_owner").BirthdaySeason, Content.Resident("cafe_owner").BirthdayDay));
    }

    [Fact]
    public void AChat_GivesTwentyPoints_OnceADay()
    {
        var state = new ResidentState();

        var first = FriendshipService.Chat(state, Shopkeeper, Monday, 1, Content);
        var second = FriendshipService.Chat(state, Shopkeeper, Monday, 1, Content);
        var nextDay = FriendshipService.Chat(state, Shopkeeper, Monday.Next(), 1, Content);

        Assert.Equal((20, 0, 20), (first.PointsGained, second.PointsGained, nextDay.PointsGained));
        Assert.Equal(40, state.Points);
        Assert.True(FriendshipService.ChattedToday(state, Monday.Next()));
        Assert.True(state.Met);
    }

    [Fact]
    public void EverydayLines_AreSaidInOrder_AndTheLastOneRepeats()
    {
        var state = new ResidentState();
        var date = Monday;
        var said = new List<string?>();

        for (int i = 0; i < 5; i++)
        {
            said.Add(FriendshipService.Chat(state, Shopkeeper, date, 1, Content).Line);
            date = date.Next();
        }

        var lines = Shopkeeper.Lines["ch1"];
        Assert.Equal([lines[0], lines[1], lines[2], lines[2], lines[2]], said);
    }

    [Fact]
    public void ASecondChatTheSameDay_RepeatsTheLine_WithoutPoints()
    {
        var state = new ResidentState();

        string? first = FriendshipService.Chat(state, Shopkeeper, Monday, 1, Content).Line;
        string? again = FriendshipService.Chat(state, Shopkeeper, Monday, 1, Content).Line;

        Assert.Equal(first, again);
    }

    [Fact]
    public void ANewChapter_StartsItsOwnLines_FallingBackToEarlierOnes()
    {
        var grower = Content.Resident("neighbouring_grower");

        Assert.Equal(grower.Lines["ch3"], FriendshipService.LinesFor(grower, 3));
        Assert.Equal(grower.Lines["ch3"], FriendshipService.LinesFor(grower, 2)); // nothing earlier: the first lines they have
        Assert.Equal(Shopkeeper.Lines["ch1"], FriendshipService.LinesFor(Shopkeeper, 2)); // chapter 2 has none yet: the latest earlier chapter
    }

    [Fact]
    public void ALikedGift_GivesForty_AnotherGiftFifteen_OnceAWeek()
    {
        var liked = new ResidentState();
        var other = new ResidentState();

        Assert.Equal(40, FriendshipService.Gift(liked, Shopkeeper, "lettuce", Monday, Content).PointsGained);
        Assert.Equal(15, FriendshipService.Gift(other, Shopkeeper, "pumpkin", Monday, Content).PointsGained);

        var sameWeek = FriendshipService.Gift(liked, Shopkeeper, "lettuce", Monday.AddDays(3), Content);
        Assert.False(sameWeek.Result.Ok);
        Assert.Equal("One gift a week is plenty. Try again next week.", sameWeek.Result.Reason);
        Assert.Equal(40, liked.Points);

        Assert.Equal(40, FriendshipService.Gift(liked, Shopkeeper, "lettuce", Monday.AddDays(7), Content).PointsGained);
    }

    [Fact]
    public void ABirthday_DoublesAGift_AndHasItsOwnLine()
    {
        var state = new ResidentState();
        var birthday = new GameDate(1, Season.Summer, 6);

        var outcome = FriendshipService.Gift(state, Shopkeeper, "lettuce", birthday, Content);

        Assert.True(FriendshipService.IsBirthday(Shopkeeper, birthday));
        Assert.Equal(80, outcome.PointsGained);
        Assert.Equal(Shopkeeper.BirthdayLine, outcome.Line);
    }

    [Fact]
    public void ADelivery_GivesThirty()
    {
        var state = new ResidentState();

        Assert.Equal(30, FriendshipService.Delivery(state, Content));
        Assert.Equal(30, state.Points);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 1)]
    [InlineData(349, 3)]
    [InlineData(500, 5)]
    public void Hearts_AreAHundredPointsEach(int points, int hearts)
    {
        var state = new ResidentState { Points = points };

        Assert.Equal(hearts, FriendshipService.Hearts(state, Content));
        Assert.Equal($"{hearts} of 5 hearts", FriendshipService.HeartWords(state, Content));
    }

    [Fact]
    public void Points_StopAtFiveHundred_AndNeverGoDown()
    {
        var state = new ResidentState { Points = 490 };

        Assert.Equal(10, FriendshipService.Add(state, 40, Content));
        Assert.Equal(500, state.Points);
        Assert.Equal(0, FriendshipService.Add(state, -50, Content));
        Assert.Equal(500, state.Points);
    }

    [Fact]
    public void ThankYous_ComeAtThreeAndFiveHearts_OnceEach()
    {
        var state = new ResidentState { Points = 290 };

        var atThree = FriendshipService.Chat(state, Shopkeeper, Monday, 1, Content);
        Assert.Equal(("compost", 5), (atThree.ThankYou!.Item, atThree.ThankYou.Quantity));
        Assert.Null(FriendshipService.Chat(state, Shopkeeper, Monday.Next(), 1, Content).ThankYou);

        state.Points = 495;
        var atFive = FriendshipService.Chat(state, Shopkeeper, Monday.AddDays(2), 1, Content);
        Assert.Equal(("timber", 20), (atFive.ThankYou!.Item, atFive.ThankYou.Quantity));
        Assert.Null(FriendshipService.PendingThankYou(state, Shopkeeper, Content));
    }

    [Fact]
    public void JumpingStraightToFiveHearts_StillGivesTheThreeHeartThanksFirst()
    {
        var state = new ResidentState { Points = 500 };

        Assert.Equal(3, FriendshipService.PendingThankYou(state, Shopkeeper, Content)!.Hearts);
        Assert.Equal(5, FriendshipService.PendingThankYou(state, Shopkeeper, Content)!.Hearts);
        Assert.Null(FriendshipService.PendingThankYou(state, Shopkeeper, Content));
    }

    [Theory]
    [InlineData("shopkeeper", Weekday.Sunday, "store")]
    [InlineData("cafe_owner", Weekday.Tuesday, "cafe")]
    [InlineData("cafe_owner", Weekday.Sunday, "market")]
    [InlineData("school_cook", Weekday.Wednesday, "store")]
    [InlineData("school_cook", Weekday.Saturday, "market")]
    [InlineData("school_cook", Weekday.Sunday, null)]
    [InlineData("care_worker", Weekday.Friday, "store")]
    [InlineData("care_worker", Weekday.Monday, null)]
    [InlineData("delivery_driver", Weekday.Saturday, "bus")]
    [InlineData("market_regular", Weekday.Sunday, "market")]
    [InlineData("neighbouring_grower", Weekday.Monday, "mill")]
    [InlineData("neighbouring_grower", Weekday.Friday, "mill")]
    [InlineData("neighbouring_grower", Weekday.Saturday, "market")]
    public void Schedules_SayWhereEachResidentIs(string id, Weekday weekday, string? place)
    {
        var date = GameDate.Start.AddDays((int)weekday);

        Assert.Equal(weekday, date.Weekday);
        Assert.Equal(place, FriendshipService.LocationOn(Content.Resident(id), date));
    }

    [Theory]
    [InlineData(false, Weekday.Saturday, "bus")]
    [InlineData(true, Weekday.Saturday, "depot")]
    [InlineData(true, Weekday.Monday, null)]
    public void TheDriver_MovesToTheDepot_OnceTheyHaveTalkedAboutIt(bool talked, Weekday weekday, string? place)
    {
        var state = new GameState
        {
            Seed = 1,
            Rng = Domain.Rng.RngStreams.FromSeed(1),
            Forecast = Forecast.Create(GameDate.Start, Content.Weather, Domain.Rng.Pcg32.Seeded(1, 1)),
            Player = new PlayerState { Stamina = new Domain.Player.Stamina(100, 100) },
            Inventory = new Domain.Inventory.PlayerInventory(200, 500),
            Wallet = new Domain.Economy.Wallet(0),
        };
        if (talked) StoryService.MarkSeen(state, "ch4_depot");

        Assert.Equal(place, FriendshipService.LocationOn(
            Content.Resident("delivery_driver"), GameDate.Start.AddDays((int)weekday), state, Content));
    }

    [Fact]
    public void EveryLike_AndEveryThankYou_IsARealItem()
    {
        Assert.Empty(ContentValidator.Validate(Content));
        foreach (var r in Content.Residents.Values)
        {
            Assert.All(r.Likes, like => Assert.True(Content.Items.ContainsKey(like), $"{r.Id} likes {like}"));
            Assert.Equal([3, 5], r.ThankYous.Select(t => t.Hearts).Order());
        }
    }
}
