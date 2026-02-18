using FarkleOne.ViewModels;

namespace FarkleOne.Animations;

public static class DiceAnimationHelper
{
    private static readonly Random _rng = new();

    public static async Task AnimateRollAsync(
        IEnumerable<DieViewModel> rollingDice,
        int durationMs = 850,
        CancellationToken ct = default)
    {
        var diceList = rollingDice.ToList();
        if (!diceList.Any()) return;

        foreach (var d in diceList)
            d.IsRolling = true;

        int elapsed = 0;
        const int interval = 80;

        while (elapsed < durationMs && !ct.IsCancellationRequested)
        {
            foreach (var d in diceList)
                d.AnimationFace = _rng.Next(1, 7);

            await Task.Delay(interval, ct).ConfigureAwait(false);
            elapsed += interval;
        }

        foreach (var d in diceList)
            d.IsRolling = false;
    }
}
