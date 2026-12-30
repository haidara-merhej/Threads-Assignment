using System.Diagnostics;
using OrderProcessing.Phase4.Carriers;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase4.Services;

public class ShippingQuoteService
{
    private readonly List<IShippingCarrier> _shippingCarriers;
    private record CarrierTask(string CarrierName, Task<decimal> QuoteTask, long StartTime);
    public ShippingQuoteService(List<IShippingCarrier> shippingCarriers)
    {
        _shippingCarriers = shippingCarriers;
    }

    public async Task<ShippingQuote> GetFastestQuoteAsync(Order order, CancellationToken ct)
    {
        CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromMilliseconds(1200));

        var qouteTasks = _shippingCarriers.Select(carrier=>
        {
            return new CarrierTask(
               CarrierName: carrier.GetType().Name,
               QuoteTask: carrier.GetQuoteAsync(order, cts.Token),
               StartTime: Stopwatch.GetTimestamp()
               
            );
        }).ToList();

        while(qouteTasks.Count() > 0)
        {
            try
            {
                var completedTask = await Task.WhenAny(qouteTasks.Select(task => task.QuoteTask));

                var carrierTask = qouteTasks.First(x => x.QuoteTask == completedTask);
                
                qouteTasks.Remove(carrierTask);

                if(completedTask.IsCompletedSuccessfully)
                {
                    var carrierName = carrierTask.CarrierName;
                    var price = await carrierTask.QuoteTask;
                    var elapsedMs = Stopwatch.GetElapsedTime(carrierTask.StartTime).TotalMilliseconds;

                    foreach(var pending in qouteTasks.Where(x => x.QuoteTask.IsCompleted))
                    {
                        var pendingTask = qouteTasks.FirstOrDefault(carrier => carrier == pending);

                        Log.Info($"[{pendingTask?.CarrierName}] cancelled");
                    }

                    cts.Cancel();
                    return new ShippingQuote(carrierName, price, elapsedMs);
                }
            }
            catch(ShippingProviderUnavailableException)
            {
                
            }
            catch(OperationCanceledException)
            {
                if(ct.IsCancellationRequested)
                    throw;
                
                if(cts.IsCancellationRequested)
                    return new ShippingQuote("Flat rate", 25.00m, 0);

                throw;
            }
        }

        throw new ShippingProviderUnavailableException("All carriers failed");
    }
}

