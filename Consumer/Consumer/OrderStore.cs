using System.Collections.Concurrent;
//Thread safe inmemory storage for received orders (with shipping cost included)
public class OrderStore
{
    private readonly ConcurrentDictionary<string, StoredOrder> _orders = new();

    public void Save(string orderId, StoredOrder value)
    {
        //Insert or update by orderId
        _orders[orderId] = value;
    }

    public bool TryGet(string orderId, out StoredOrder value)
    {
        return _orders.TryGetValue(orderId, out value);
    }
}

public class StoredOrder
{
    public Order Order { get; set; } = default!;
    public decimal ShippingCost { get; set; }           // 2% of totalAmount
}