using OrderProcessing.Phase1;
using OrderProcessing.Shared.Storage;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase1.Services;
using OrderProcessing.Phase2;
using OrderProcessing.Phase2.Services;
using OrderProcessing.Phase3;
using OrderProcessing.Phase3.Services;
using OrderProcessing.Phase3.Services.SyncServices;

var dataSeeder = new DataSeeder();
var jsonFileStore = new JsonFileStore();
var incomingOrderRepository =  new IncomingOrderRepository(jsonFileStore);

// Shared Async Repositories
var orderRepository = new OrderRepository(jsonFileStore, [13]);
var customerRepository = new CustomerRepository(jsonFileStore);
var productRepository = new ProductRepository(jsonFileStore);
var couponRepository = new CouponRepository(jsonFileStore);


// Shared Sync Repositories
var syncOrderRepository = new SyncOrderRepository(jsonFileStore);
var syncCustomerRepository = new SyncCustomerRepository(jsonFileStore);
var syncProductRepository = new SyncProductRepository(jsonFileStore);
var syncCouponRepository = new SyncCouponRepository(jsonFileStore);

await Run();



async Task Run()
{
    DisplayMenu();
    var choice = Console.ReadLine();
    int phase;

    if(!int.TryParse(choice, out phase))
    {
        Console.WriteLine("\nInvalid choice. Please select a valid option (1-5)");
        return;
    }

    switch(phase)
    {
        case 1:
            await RunPhase1();
            break;
        case 2:
            await RunPhase2();
            break;
        case 3:
            await RunPhase3();
            break;
        case 5:
            {
                await RunPhase1();
                await RunPhase2();
                break;
            }
        default:
            {
                Console.WriteLine("Invalid phase.");
                break;
            }
    }

}

void DisplayMenu()
{
    Console.WriteLine("================================");
    Console.WriteLine("         ORDER PROCESSING       ");
    Console.WriteLine("================================\n");

    Console.WriteLine("Select a phase to run:\n");

    Console.WriteLine("1. Phase 1 — Async Data Access Layer");
    Console.WriteLine("2. Phase 2 — Concurrent Processing");
    Console.WriteLine("3. Phase 3 — Full Checkout Workflow");
    Console.WriteLine("4. Phase 4 — Scale-Up");
    Console.WriteLine("5. All Phases");

    Console.Write("Enter your choice: ");

}

async Task RunPhase1()
{


    var syncOrderValidator = new SyncOrderValidator(syncOrderRepository, syncCustomerRepository, syncProductRepository, syncCouponRepository);

    var asyncOrderValidator = new OrderValidator(orderRepository, customerRepository, productRepository, couponRepository);


    Phase1Runner phase1Runner = new Phase1Runner(dataSeeder, incomingOrderRepository, syncOrderValidator, asyncOrderValidator, orderRepository);


    await phase1Runner.RunAsync();
}

async Task RunPhase2()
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

    await phase2Runner.RunAsync();
}

async Task RunPhase3()
{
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
    EmailService normalEmailService = new EmailService(jsonFileStore, failAttempts);
    PaymentGateway normalPaymentGateway = new PaymentGateway(jsonFileStore, timeoutOrderIds, declinedOrderIds);

    EmailService comparisonEmailService = new EmailService(jsonFileStore, []);
    PaymentGateway comparisonPaymentGateway = new PaymentGateway(jsonFileStore, [], []);
    PricingService pricingService = new PricingService(productRepository, customerRepository, couponRepository, []);

    // Sync Services
    SyncCustomerService syncCustomerService = new SyncCustomerService(syncCustomerRepository);
    SyncInventoryService syncInventoryService = new SyncInventoryService(syncProductRepository);
    SyncEmailService syncEmailService = new SyncEmailService(jsonFileStore, []);
    SyncPaymentGateway syncPaymentGateway = new SyncPaymentGateway(jsonFileStore, [], []);
    SyncPricingService syncPricingService = new SyncPricingService(syncProductRepository, syncCustomerRepository,
        syncCouponRepository, []);

    OrderProcessor normalOrderProcessor = new OrderProcessor(customerService, inventoryService, normalEmailService,
     normalPaymentGateway, pricingService, orderRepository);

    OrderProcessor comparisonOrderProcessor = new OrderProcessor(customerService, inventoryService, 
        comparisonEmailService, comparisonPaymentGateway, pricingService, orderRepository);

    
    SyncOrderProcessor syncOrderProcessor = new SyncOrderProcessor(syncCustomerService, syncInventoryService,
        syncEmailService, syncPaymentGateway, syncPricingService, syncOrderRepository);
    

    Phase3Runner phase3Runner = new Phase3Runner(dataSeeder, normalOrderProcessor, syncOrderProcessor,
         comparisonOrderProcessor, incomingOrderRepository, orderRepository, customerRepository);

    await phase3Runner.RunAsync();
}