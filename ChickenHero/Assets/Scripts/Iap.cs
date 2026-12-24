using System;
using UnityEngine;
using UnityEngine.Purchasing;

public class Iap
{
    private readonly Action<string, string> owned;
    private StoreController store;
    private Action<bool> restoring;

    public string Status { get; private set; } = "스토어 연결 중...";

    public Iap(Action<string, string> owned) => this.owned = owned;

    public void Connect()
    {
        try
        {
            store = UnityIAPServices.StoreController();
            store.OnStoreConnected += () => { };
            store.OnPurchasePending += OnPending;
            store.OnPurchaseConfirmed += order => { if (order is FailedOrder failed) Debug.LogWarning($"confirm failed: {failed.FailureReason} {failed.Details}"); };
            store.OnPurchaseFailed += OnFailed;
            store.OnPurchaseDeferred += deferred => Status = "결제 승인 대기 중이에요";
            store.OnStoreDisconnected += failure => Fail("스토어에 연결할 수 없어요");
            store.OnProductsFetched += products => { Status = ""; store.FetchPurchases(); };
            store.OnProductsFetchFailed += failure => Fail("상품 정보를 불러오지 못했어요");
            store.OnPurchasesFetched += orders =>
            {
                foreach (var order in orders.ConfirmedOrders) Give(order, true);
                foreach (var order in orders.PendingOrders) Give(order, false);
                Finish(true);
            };
            store.OnPurchasesFetchFailed += failure => { Debug.LogWarning($"fetch purchases failed: {failure.Message}"); Finish(false); };
        }
        catch (Exception e)
        {
            Fail("스토어에 연결할 수 없어요");
            Debug.LogWarning(e);
            return;
        }
        Load();
    }

    private async void Load()
    {
        try
        {
            if (store.GetConnectionState() != ConnectionState.Connected) await store.Connect();
            store.FetchProducts(Data.Products.ConvertAll(p => new ProductDefinition(p.ProductId, p.Consumable == 1 ? ProductType.Consumable : ProductType.NonConsumable)));
        }
        catch (Exception e)
        {
            Fail("스토어에 연결할 수 없어요");
            Debug.LogWarning(e);
        }
    }

    public void Restore(Action<bool> done)
    {
        restoring = done;
        if (store == null) Connect();
        else if (Price(Economy.RemoveAds) == null || store.GetConnectionState() != ConnectionState.Connected) Load();
        else store.FetchPurchases();
    }

    private void Finish(bool answered)
    {
        var done = restoring;
        restoring = null;
        done?.Invoke(answered);
    }

    private void Fail(string message)
    {
        Status = message;
        Finish(false);
    }

    private void OnFailed(FailedOrder failed)
    {
        Status = failed.FailureReason == PurchaseFailureReason.UserCancelled ? "결제를 취소했어요" : "결제하지 못했어요";
        if (failed.FailureReason == PurchaseFailureReason.DuplicateTransaction || failed.FailureReason == PurchaseFailureReason.ExistingPurchasePending) store.FetchPurchases();
    }

    public string Price(string id)
    {
        var product = store?.GetProductById(id);
        return product != null && product.availableToPurchase ? product.metadata.localizedPriceString : null;
    }

    public void Buy(string id)
    {
        Status = "";
        store.PurchaseProduct(id);
    }

    private bool Give(Order order, bool confirmed)
    {
        bool known = false;
        foreach (var item in order.CartOrdered.Items())
        {
            var product = Data.Products.Find(p => p.ProductId == item.Product.definition.id);
            if (product == null || confirmed && product.Consumable == 1) continue;
            owned(product.ProductId, order.Info.TransactionID);
            known = true;
        }
        return known;
    }

    private void OnPending(PendingOrder order)
    {
        if (Give(order, false)) store.ConfirmPurchase(order);
    }
}
