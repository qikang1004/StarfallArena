using System;
using System.Linq;
using Starfall.Mobile.Core;

static class ShopTrials
{
    public static void Run()
    {
        var match = new MatchSimulation { Paused = true };
        var player = match.Player;
        Check(match.GetPurchaseStatus(Item.Book, out var missingGold) == PurchaseStatus.Available && missingGold == 0,
            "opening book should be affordable");
        Check(match.Buy(Item.Book) && player.Gold == 80 && player.Power == 110 && player.Items.Count == 1,
            "buy once and update stats immediately");
        Denied(match, Item.Sword, PurchaseStatus.InsufficientGold, 270);
        Check(match.Time == 0 && !match.Started, "shopping does not start the match");

        match = new MatchSimulation();
        player = match.Player;
        player.Reward(-81, 0);
        Denied(match, Item.Book, PurchaseStatus.InsufficientGold, 1);
        player.Reward(1, 0);
        Check(match.Buy(Item.Book, out var status, out missingGold) && status == PurchaseStatus.Available &&
            missingGold == 0 && player.Gold == 0, "exactly enough gold");

        match = new MatchSimulation();
        player = match.Player;
        Check(match.Buy(Item.Boots) && player.Gold == 240, "boots opening");
        Denied(match, Item.Boots, PurchaseStatus.InsufficientGold, 20);
        player.Reward(20, 0);
        Denied(match, Item.Boots, PurchaseStatus.AlreadyOwned);

        match = new MatchSimulation { Paused = true };
        player = match.Player;
        Check(match.GetPurchaseStatus(Item.Sword, out _) == PurchaseStatus.Available, "sword is affordable before buying a book");
        Check(match.Buy(Item.Book), "another purchase changes the current balance");
        Denied(match, Item.Sword, PurchaseStatus.InsufficientGold, 270);

        match = new MatchSimulation { Paused = true };
        player = match.Player;
        Check(match.Buy(Item.Boots) && match.Buy(Item.Charm) && player.Gold == 20 && player.Items.Count == 2,
            "both opening items work during the same pause");
        player.Reward(4 * MatchSimulation.Price(Item.Book) - player.Gold, 0);
        for (int i = 0; i < 4; i++) Check(match.Buy(Item.Book), "stackable book");
        Check(player.Items.Count == 6 && player.Gold == 0, "filled inventory and spent all gold");
        Denied(match, Item.Boots, PurchaseStatus.InventoryFull);
        Denied(match, (Item)999, PurchaseStatus.InvalidItem);

        match = new MatchSimulation();
        player = match.Player;
        player.TakeDamage(100000);
        var previousMaxHp = player.MaxHp;
        Check(match.Buy(Item.Gem) && player.MaxHp == previousMaxHp + 360 && player.Hp == 0 &&
            player.Respawn > 0, "gem raises maximum health without reviving a dead hero");
        match.Start();
        var tower = match.Units.First(u => u.Kind == UnitKind.Tower && u.Team == Team.Red);
        var crystal = match.Units.First(u => u.Kind == UnitKind.Base && u.Team == Team.Red);
        match.Damage(match.Bot, match.Units.First(u => u.Kind == UnitKind.Tower && u.Team == Team.Blue), 100000, DamageSource.Attack);
        match.Damage(match.Bot, match.Units.First(u => u.Kind == UnitKind.Base && u.Team == Team.Blue), 100000, DamageSource.Attack);
        Check(match.Winner == Team.Red, "shop lock fixture reaches a real conclusion");
        Check(tower.IsAlive && crystal.IsAlive, "winner won by destroying the opposing crystal");
        player.Reward(1000, 0);
        Denied(match, Item.Charm, PurchaseStatus.MatchFinished);
        Denied(match, (Item)999, PurchaseStatus.MatchFinished);

        var fresh = new MatchSimulation(HeroId.Gale);
        Check(fresh.Player.Gold == 500 && fresh.Player.Items.Count == 0 &&
            fresh.GetPurchaseStatus(Item.Boots, out _) == PurchaseStatus.Available, "a new match clears purchase state");
        Console.WriteLine("Shop purchase status, limits, transactions and reset passed");
    }

    private static void Denied(MatchSimulation match, Item item, PurchaseStatus expected, int expectedMissingGold = 0)
    {
        var before = Snapshot(match.Player);
        var status = match.GetPurchaseStatus(item, out int missingGold);
        Check(status == expected && missingGold == expectedMissingGold, $"preview {item}: {status}, {missingGold}");
        Check(before.Equals(Snapshot(match.Player)), "preview is read only");
        Check(!match.Buy(item, out status, out missingGold) && status == expected && missingGold == expectedMissingGold,
            $"purchase and preview agree for {item}");
        Check(before.Equals(Snapshot(match.Player)), "rejected purchase does not change player state");
    }

    private static (int Gold, string Items, float Hp, float MaxHp, float Mp, float MaxMp, float Speed,
        float Attack, float Power, float Respawn) Snapshot(MobileHero player) =>
        (player.Gold, string.Join(",", player.Items), player.Hp, player.MaxHp, player.Mp, player.MaxMp,
            player.Speed, player.AttackDamage, player.Power, player.Respawn);

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
