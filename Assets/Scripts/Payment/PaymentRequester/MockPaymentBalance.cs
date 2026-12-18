using Newtonsoft.Json;
using UnityEngine.Scripting;

public sealed class MockPaymentBalance
{
    public string UserId { get; }
    public long Balance { get; }

    [JsonConstructor, Preserve]
    public MockPaymentBalance(string userId, long balance)
    {
        UserId = userId;
        Balance = balance;
    }
}
