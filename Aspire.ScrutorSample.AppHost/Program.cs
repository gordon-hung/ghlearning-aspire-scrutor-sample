var builder = DistributedApplication.CreateBuilder(args);

var mongo = builder.AddMongoDB("Mongo");
var mongodb = mongo.AddDatabase("Mongodb");

var redis = builder.AddRedis("Redis").WithRedisCommander();

builder.AddDotnetProject("aspire-scrutorsample-restful", "../Aspire.ScrutorSample.RESTful/Aspire.ScrutorSample.RESTful.csproj")
	.WithReference(mongodb)
	.WithReference(redis)
	.WaitFor(mongodb)
	.WaitFor(redis);

builder.Build().Run();
