using System.Threading.Tasks;

public interface IAPPaymentProvider : IPaymentProvider
{
    /// <summary>服务端验单和发货完成后，向商店确认指定交易。</summary>
    Task ConfirmPurchaseAsync(string transactionId);
}
