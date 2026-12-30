using OrderProcessing.Phase1;
using OrderProcessing.Shared.Storage;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase1.Services;
using OrderProcessing.Phase2;
using OrderProcessing.Phase2.Services;
using OrderProcessing.Phase3;
using OrderProcessing.Phase3.Services;
using OrderProcessing.Phase3.Services.SyncServices;
using OrderProcessing.Phase4;
using OrderProcessing.Phase4.Services;
using OrderProcessing.Phase4.Carriers;

CancellationTokenSource cts = new CancellationTokenSource();

if(args.Length >= 3 && args[1] == "--cancel-after")
{
    if(int.TryParse(args[2], out int milliseconds))
    {
        cts.CancelAfter(milliseconds);
    }
}

var dataSeeder = new DataSeeder();
var jsonFileStore = new JsonFileStore();
var incomingOrderRepository =  new IncomingOrderRepository(jsonFileStore);

// Async Repositories
var orderRepository = new OrderRepository(jsonFileStore, [13]);
var customerRepository = new CustomerRepository(jsonFileStore);
var productRepository = new ProductRepository(jsonFileStore);
var couponRepository = new CouponRepository(jsonFileStore);
var emailRepository = new EmailRepository(jsonFileStore, orderRepository);
var paymentRepository = new PaymentRepository(jsonFileStore, orderRepository);

// Sync Repositories
var syncOrderRepository = new SyncOrderRepository(jsonFileStore);
var syncCustomerRepository = new SyncCustomerRepository(jsonFileStore);
var syncProductRepository = new SyncProductRepository(jsonFileStore);
var syncCouponRepository = new SyncCouponRepository(jsonFileStore);


Dictionary<int, int> failAttempts = new Dictionary<int, int>
{
    [3] = 2,
    [17] = int.MaxValue
};

IEnumerable<int> timeoutOrderIds = [5];
IEnumerable<int> declinedOrderIds = [8];

// Async Services
CustomerService customerService = new CustomerService(customerRepository);
InventoryService inventoryService = new InventoryService(productRepository);
EmailService emailService = new EmailService(jsonFileStore, emailRepository, failAttempts);
PaymentGateway paymentGateway = new PaymentGateway(paymentRepository, timeoutOrderIds, declinedOrderIds);

// Sync Services
SyncCustomerService syncCustomerService = new SyncCustomerService(syncCustomerRepository);
SyncInventoryService syncInventoryService = new SyncInventoryService(syncProductRepository);
SyncEmailService syncEmailService = new SyncEmailService(jsonFileStore, []);
SyncPaymentGateway syncPaymentGateway = new SyncPaymentGateway(jsonFileStore, [], []);
SyncPricingService syncPricingService = new SyncPricingService(syncProductRepository, syncCustomerRepository,
    syncCouponRepository, []);

await Run(cts.Token);



async Task Run(CancellationToken ct = default)
{
    if(args.Length > 0)
    {
        switch(args[0].ToLower())
        {
            case "phase1":
                await RunPhase1(ct);
                break;
            case "phase2":
                await RunPhase2(ct);
                break;
            case "phase3":
                await RunPhase3(ct);
                break;
            case "phase4":
                await RunPhase4(ct);
                break;
            case "all":
                await RunPhase1(ct);
                await RunPhase2(ct);
                await RunPhase3(ct);
                await RunPhase4(ct);
                break;
            default:
                {
                    Console.WriteLine("Invalid phase.");
                    break;
                }
        }

    }
}

async Task RunPhase1(CancellationToken ct = default)
{


    var syncOrderValidator = new SyncOrderValidator(syncOrderRepository, syncCustomerRepository, syncProductRepository, syncCouponRepository);

    var asyncOrderValidator = new OrderValidator(orderRepository, customerRepository, productRepository, couponRepository);


    Phase1Runner phase1Runner = new Phase1Runner(dataSeeder, incomingOrderRepository, syncOrderValidator, asyncOrderValidator, orderRepository);


    await phase1Runner.RunAsync(ct);
}

async Task RunPhase2(CancellationToken ct = default)
{
    IEnumerable<int> failShippingForOrderIds = [7];
    PricingService pricingService = new PricingService(productRepository, customerRepository, couponRepository,
        failShippingForOrderIds);

    OrderPricer orderPricer = new OrderPricer(pricingService);

    RaceConditionDemo raceConditionDemo = new RaceConditionDemo(productRepository);
    DataSeeder dataSeeder = new DataSeeder();

    OrderValidator orderValidator= new OrderValidator(orderRepository, customerRepository, productRepository,
         couponRepository);

    InvoiceGenerator invoiceGenerator = new InvoiceGenerator();

    OrderProcessorV2 orderProcessorV2 = new OrderProcessorV2(productRepository, orderRepository, orderPricer,
        invoiceGenerator);

    ReportGenerator reportGenerator = new ReportGenerator(orderRepository, productRepository, jsonFileStore);

    Phase2Runner phase2Runner = new Phase2Runner(orderRepository, orderPricer, raceConditionDemo, dataSeeder,
        orderValidator, orderProcessorV2, productRepository, incomingOrderRepository, reportGenerator);

    await phase2Runner.RunAsync(ct);
}

async Task RunPhase3(CancellationToken ct = default)
{
    EmailService comparisonEmailService = new EmailService(jsonFileStore, emailRepository, []);
    PaymentGateway comparisonPaymentGateway = new PaymentGateway(paymentRepository, [], []);
    PricingService pricingService = new PricingService(productRepository, customerRepository, couponRepository, []);

    OrderProcessor normalOrderProcessor = new OrderProcessor(customerService, inventoryService, emailService,
     paymentGateway, pricingService, orderRepository);

    OrderProcessor comparisonOrderProcessor = new OrderProcessor(customerService, inventoryService, 
        comparisonEmailService, comparisonPaymentGateway, pricingService, orderRepository);

    
    SyncOrderProcessor syncOrderProcessor = new SyncOrderProcessor(syncCustomerService, syncInventoryService,
        syncEmailService, syncPaymentGateway, syncPricingService, syncOrderRepository);
    

    Phase3Runner phase3Runner = new Phase3Runner(dataSeeder, normalOrderProcessor, syncOrderProcessor,
         comparisonOrderProcessor, incomingOrderRepository, orderRepository, customerRepository);

    await phase3Runner.RunAsync(ct);
}

async Task RunPhase4(CancellationToken ct = default)
{
    PricingService pricingService = new PricingService(productRepository, customerRepository, couponRepository, []);
    
    OrderProcessor orderProcessor = new OrderProcessor(customerService, inventoryService, emailService,
        paymentGateway, pricingService, orderRepository);

    CustomerDashboardService customerDashboardService = new CustomerDashboardService(customerRepository,
        orderRepository, emailRepository, paymentRepository, failPaymentsForCustomerIds: [99]);

    List<IShippingCarrier> shippingCarriers = new()
    {
        new FastShip([6], pricingService),
        new CairoExpress([6], pricingService),
        new NileCourier([6], pricingService)    
    };

    ShippingQuoteService shippingQuoteService = new(shippingCarriers);

    EmailService testEmailService = new EmailService(jsonFileStore, emailRepository, []);
    Phase4Runner phase4Runner = new Phase4Runner(dataSeeder, incomingOrderRepository, orderProcessor,
        customerDashboardService, orderRepository, shippingQuoteService, testEmailService, emailRepository);

    await phase4Runner.RunAsync(ct);
}