using System.Text.Json.Serialization;

namespace MailToActivityLog2.Core.Activities;

[JsonConverter(typeof(JsonStringEnumConverter<Priority>))]
public enum Priority { Low, Normal, High }