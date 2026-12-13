using System.Data.Common;
using ClickHouse.Client.ADO.Parameters;

namespace RetailMedia.Infrastructure.ClickHouse;

/// <summary>Small <see cref="DbCommand"/> helpers that keep parameter binding readable.</summary>
internal static class ClickHouseCommandExtensions
{
    /// <summary>Adds a ClickHouse-typed parameter to <paramref name="cmd"/>.</summary>
    public static void AddParameter(this DbCommand cmd, string name, string type, object value)
    {
        var parameter = (ClickHouseDbParameter)cmd.CreateParameter();
        parameter.ParameterName = name;
        parameter.ClickHouseType = type;
        parameter.Value = value;
        cmd.Parameters.Add(parameter);
    }
}
