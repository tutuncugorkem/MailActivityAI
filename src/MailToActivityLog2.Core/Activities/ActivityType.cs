using System.ComponentModel;
using System.Text.Json.Serialization;

namespace MailToActivityLog2.Core.Activities;

[JsonConverter(typeof(JsonStringEnumConverter<ActivityType>))]
public enum ActivityType
{
    [Description("In-person or video meeting: request, scheduling, confirmation or notes")]
    Meeting,
    [Description("Phone call: request, scheduling, confirmation or call summary")]
    Call,
    [Description("Customer asks for a quote, information, support or work to be done")]
    Request,
    [Description("Complaint, dissatisfaction or problem report")]
    Complaint,
    [Description("Informational message that requires no action")]
    Information,
    [Description("Newsletter, spam, marketing or automated notification; no activity needed")]
    Irrelevant,
    [Description("None of the above")]
    Other
}