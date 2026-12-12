using OrderProcessing.Phase1;
using OrderProcessing.Shared.Storage;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase1.Services;

var dataSeeder = new DataSeeder();
var jsonFileStore = new JsonFileStore();
var incomingOrderRepository =  new IncomingOrderRepository(jsonFileStore);

// Async Repositories
var orderRepository = new OrderRepository(jsonFileStore);
var customerRepository = new CustomerRepository(jsonFileStore);
var productRepository = new ProductRepository(jsonFileStore);
var couponRepository = new CouponRepository(jsonFileStore);

// Sync Repositories
var syncOrderRepository = new SyncOrderRepository(jsonFileStore);
var syncCustomerRepository = new SyncCustomerRepository(jsonFileStore);
var syncProductRepository = new SyncProductRepository(jsonFileStore);
var syncCouponRepository = new SyncCouponRepository(jsonFileStore);

var syncOrderValidator = new SyncOrderValidator(syncOrderRepository, syncCustomerRepository, syncProductRepository, syncCouponRepository);

var asyncOrderValidator = new OrderValidator(orderRepository, customerRepository, productRepository, couponRepository);


Phase1Runner phase1Runner = new Phase1Runner(dataSeeder, incomingOrderRepository, syncOrderValidator, asyncOrderValidator, orderRepository);


await phase1Runner.RunAsync();