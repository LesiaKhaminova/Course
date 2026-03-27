using Microsoft.ML;
using Microsoft.ML.Data;

namespace AiCreditRiskAnalyzer.ModelTrainer;

public static class Program
{
    private static int Main(string[] args)
    {
        var ml = new MLContext(seed: 42);

        var dataPath = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
            ? args[0]
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "bank_marketing_enriched.csv"));

        var outputPath = args.Length > 1 && !string.IsNullOrWhiteSpace(args[1])
            ? args[1]
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                "..", "..", "..", "..",
                "AiCreditRiskAnalyzer.Web", "MLModels", "credit_model.zip"));

        Console.WriteLine("AI Credit Risk Analyzer — Model Trainer (ML.NET)");
        Console.WriteLine($"Data:   {dataPath}");
        Console.WriteLine($"Output: {outputPath}");

        if (!File.Exists(dataPath))
        {
            Console.Error.WriteLine("ERROR: Training data file not found.");
            return 2;
        }

        var data  = ml.Data.LoadFromTextFile<TrainingRow>(dataPath, hasHeader: true,
                                                           separatorChar: ',', allowQuoting: true);
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

        var pipeline = ml.Transforms.CopyColumns("Label", nameof(TrainingRow.CreditApproved))
            .Append(ml.Transforms.Categorical.OneHotEncoding("JobEncoded",      nameof(TrainingRow.Job)))
            .Append(ml.Transforms.Categorical.OneHotEncoding("MaritalEncoded",  nameof(TrainingRow.MaritalStatus)))
            .Append(ml.Transforms.Categorical.OneHotEncoding("EducationEncoded",nameof(TrainingRow.Education)))
            .Append(ml.Transforms.Categorical.OneHotEncoding("LoansEncoded",    nameof(TrainingRow.ExistingLoans)))
            .Append(ml.Transforms.Categorical.OneHotEncoding("ClientTypeEncoded",nameof(TrainingRow.ClientType)))
            .Append(ml.Transforms.Concatenate("Features",
                nameof(TrainingRow.Age),
                nameof(TrainingRow.MonthlyIncome),
                nameof(TrainingRow.CreditAmount),
                nameof(TrainingRow.CreditTermMonths),
                nameof(TrainingRow.ContactHistory),
                "JobEncoded", "MaritalEncoded", "EducationEncoded",
                "LoansEncoded", "ClientTypeEncoded"))
            .Append(ml.Transforms.NormalizeMinMax("Features"))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: "Label",
                featureColumnName: "Features"));

        Console.WriteLine("Training…");
        var model = pipeline.Fit(split.TrainSet);

        Console.WriteLine("Evaluating…");
        var predictions = model.Transform(split.TestSet);
        var metrics     = ml.BinaryClassification.Evaluate(predictions, labelColumnName: "Label");

        Console.WriteLine($"Accuracy: {metrics.Accuracy:0.000}");
        Console.WriteLine($"AUC:      {metrics.AreaUnderRocCurve:0.000}");
        Console.WriteLine($"F1Score:  {metrics.F1Score:0.000}");

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        using var fs = File.Create(outputPath);
        ml.Model.Save(model, split.TrainSet.Schema, fs);

        Console.WriteLine("Done.");
        return 0;
    }

    private class TrainingRow
    {
        [LoadColumn(0)]  public float  Age              { get; set; }
        [LoadColumn(1)]  public string Job              { get; set; } = "";
        [LoadColumn(2)]  public string MaritalStatus    { get; set; } = "";
        [LoadColumn(3)]  public string Education        { get; set; } = "";
        [LoadColumn(4)]  public float  MonthlyIncome    { get; set; }
        [LoadColumn(5)]  public string ExistingLoans    { get; set; } = "";
        [LoadColumn(6)]  public float  CreditAmount     { get; set; }
        [LoadColumn(7)]  public float  CreditTermMonths { get; set; }
        [LoadColumn(8)]  public float  ContactHistory   { get; set; }
        [LoadColumn(9)]  public string ClientType       { get; set; } = "";
        [LoadColumn(10)] public bool   CreditApproved   { get; set; }
    }
}
