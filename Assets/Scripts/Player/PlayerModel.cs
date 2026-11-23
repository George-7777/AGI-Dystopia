public sealed class PlayerModel
{
    public EnergyModel Energy { get; }
    public ShakeModel Shake { get; }
    public CurrencyModel Currency { get; }
    public AttemptsModel Attempts { get; }

    public PlayerModel(int maxAttempts = 3)
    {
        Energy = new EnergyModel();
        Shake = new ShakeModel(Energy);
        Currency = new CurrencyModel();
        Attempts = new AttemptsModel(maxAttempts);
    }

    public PlayerModel(PlayerConfig config)
    {
        Energy = new EnergyModel(config);
        Shake = new ShakeModel(config, Energy);
        Currency = new CurrencyModel(config.defaultScoreMultiply, config.minLevelReward, config.maxLevelReward);
        Attempts = new AttemptsModel(config.maxAttempts);
    }

    public void ProcessFail()
    {
        Energy.HandleFail();
        Shake.HandleShock();
    }

    public void AddLevelReward(float remainingTimeFraction)
    {
        Currency.AddLevelReward(remainingTimeFraction);
    }

    public void CommitRoundScore()
    {
        Currency.CommitRound();
    }

    public bool SpendAttempt()
    {
        return Attempts.TrySpend();
    }

    public void Tick(float dt)
    {
        Energy.Tick(dt);
        Shake.Tick(dt);
    }

    public void ResetAll()
    {
        Energy.Reset();
        Shake.Reset();
        Currency.Reset();
        Attempts.Reset(Attempts.Max);
    }
}
