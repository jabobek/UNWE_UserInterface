using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.DbAccess;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ISqlDataAccess, SqlDataAccess>();
builder.Services.AddSingleton<IMaterialData, MaterialData>();
builder.Services.AddSingleton<IProductData, ProductData>();
builder.Services.AddSingleton<IExpenseData, ExpenseData>();
builder.Services.AddSingleton<IPriceListData, PriceListData>();
builder.Services.AddSingleton<IBomData, BomData>();
builder.Services.AddSingleton<IOtherExpenseData, OtherExpenseData>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowReactApp");
app.UseAuthorization();
app.MapControllers();
app.Run();