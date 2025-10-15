using SporeAccountingML.App.Services;
using SporeAccountingML.App.Domain;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 配置 CORS（允许前端调用）
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 注册渐进式学习管理器（MongoDB版本）
builder.Services.AddSingleton<ProgressiveLearningManager>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var modelPath = config["ML:ModelPath"] ?? Path.Combine(AppContext.BaseDirectory, "Models", "category_model.zip");
    
    // MongoDB配置
    var connectionString = config["ML:MongoDB:ConnectionString"] ?? "mongodb://admin:admin@14.103.224.141:27017/admin";
    var databaseName = config["ML:MongoDB:DatabaseName"] ?? "SporeAccountingML";
    var collectionName = config["ML:MongoDB:FeedbackCollectionName"] ?? "UserFeedbacks";
    
    var options = new ProgressiveLearningOptions
    {
        ConfidenceThreshold = config.GetValue<float>("ML:ConfidenceThreshold", 0.4f),
        MinTrainingDataSize = config.GetValue<int>("ML:MinTrainingDataSize", 10),
        RetrainingFrequency = config.GetValue<int>("ML:RetrainingFrequency", 5),
        IncrementalBatchSize = config.GetValue<int>("ML:IncrementalBatchSize", 10)
    };
    
    return new ProgressiveLearningManager(modelPath, connectionString, databaseName, collectionName, options);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); 
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// 启动时显示信息
var learningManager = app.Services.GetRequiredService<ProgressiveLearningManager>();
var stats = learningManager.GetStats();
Console.WriteLine($"=== SporeAccountingML API 已启动 ===");
Console.WriteLine($"反馈数: {stats.TotalFeedbacks}, 训练数据: {stats.TrainingDataSize}, 模型存在: {stats.ModelExists}");
Console.WriteLine($"Swagger UI: https://localhost:7000/swagger");

app.Run();

// 单例 MLContext 工具
public static class MLContextSingleton
{
    private static readonly Microsoft.ML.MLContext _ml = new(1);
    public static Microsoft.ML.IDataView GetSchemaFromEnumerable(IEnumerable<LtrRow> rows)
    {
        return _ml.Data.LoadFromEnumerable(rows);
    }
}
