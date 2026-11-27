# MailActivityAI

Turns incoming business e-mails into structured CRM activity records using a **local LLM**.

An e-mail like *"The proposed call on Thursday at 14:00 works for us. — Thomas Becker, Müller Logistik GmbH"* (buried in HTML, quoted history, a mobile footer and a legal disclaimer) becomes this record. This is real output from `qwen2.5:3b` via the eval project:

```json
{
  "Summary": "Thomas Becker from Müller Logistik GmbH requests a call on Thursday at 14:00 to discuss delivery delays.",
  "Type": "Call",
  "CompanyName": "Müller Logistik GmbH",
  "ContactPerson": "Thomas Becker",
  "DueDateEvidence": "on Thursday at 14:00",
  "DueDate": "2026-11-26",
  "Priority": "High",
  "ActionItems": [
    "Schedule a call with Thomas Becker on Thursday at 14:00"
  ],
  "Confidence": 0.9
}
```

The run log shows why the validator exists. On the first attempt the model picked the wrong date. The validator caught it, and the retry with feedback fixed it:

```text
Cleaned test-002: 615 → 159 chars, truncated: False
Extraction test-002 (prompt v4, attempt 1): 16659 ms, tokens in/out 1577/139
Validation failed for test-002 (attempt 1/2): dueDate 2026-12-04 is a Friday, but dueDateEvidence
  mentions Thursday. Look up the correct date in the calendar.
Extraction test-002 (prompt v4, attempt 2): 5680 ms, tokens in/out 1770/137
Valid: True, attempts: 2
```

The result is a **draft**: it is meant to be reviewed by a person before it is saved to the CRM.

## How it works

```mermaid
flowchart LR
    A[Incoming mail<br/>HTML or text] --> B[MailCleaner]
    B --> C[Prompt builder<br/>rules + schema + calendar + few-shot]
    C --> D[Local LLM<br/>Ollama]
    D --> E{Schema parse<br/>+ validator}
    E -- valid --> F[ActivityLogDraft]
    E -- errors --> G[Retry with<br/>error feedback]
    G --> D
```

1. **Cleaning (no AI).** `MailCleaner` converts HTML to text with AngleSharp. It removes quoted reply history (English, German and Turkish reply headers, Outlook headers, `>` lines, `gmail_quote`), legal disclaimers and "Sent from my iPhone" footers. Signatures are kept because they carry the company name. Long mails are truncated to fit the model's context.
2. **Prompting.** The system prompt holds the extraction rules and the JSON schema, which is generated from the C# type, so the code and the prompt cannot drift apart. The user message includes a **14-day calendar** starting at the received date, so the model looks up "Thursday" instead of calculating dates. Two few-shot examples (a German quote request and a newsletter) show the expected output. The prompt is versioned (`ExtractionPrompt.Version`) and the version is logged with each call.
3. **Structured output.** The model is called through `Microsoft.Extensions.AI` (`GetResponseAsync<ActivityLogDraft>`) and must return JSON that deserializes into a typed record.
4. **Validation and self-correction.** `ActivityDraftValidator` checks the draft against the source e-mail:
   - `dueDateEvidence` must appear **word-for-word** in the e-mail, which catches made-up dates.
   - The weekday in the evidence must match the weekday of `dueDate` (English, German and Turkish day names, including Turkish suffixes such as *cumaya*).
   - Confidence must be between 0 and 1, and the summary must not be empty.

   If the check fails, the model's answer and a concrete list of errors are sent back for **one retry**. If it still fails, the draft is returned with its validation errors instead of being silently accepted.

## Project structure

```
src/
  MailToActivityLog2.Core            Domain: IncomingMail, ActivityLogDraft, validator, interfaces (no dependencies)
  MailToActivityLog2.Infrastructure  MailCleaner, LLM extractor, prompt, Ollama wiring (DI)
  MailToActivityLog2.Worker          .NET background worker host (mailbox polling: see Roadmap)
tests/
  MailToActivityLog2.UnitTests       xUnit tests for the cleaner and the validator
  MailToActivityLog2.Evals           Console app that runs the real model on a realistic e-mail
```

## Tech stack

.NET 10 · Microsoft.Extensions.AI · OllamaSharp · AngleSharp · Generic Host with options validation · xUnit

## Running it

**Prerequisites:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Ollama](https://ollama.com).

```bash
# 1. Pull the model (about 2 GB) and make sure Ollama is running
ollama pull qwen2.5:3b

# 2. Run the unit tests (no LLM needed)
dotnet test tests/MailToActivityLog2.UnitTests

# 3. Run the eval against the real model
dotnet run --project tests/MailToActivityLog2.Evals
```

Configuration is in `appsettings.json`:

```json
"Llm": {
  "Model": "qwen2.5:3b",
  "Endpoint": "http://localhost:11434",
  "Temperature": 0,
  "TimeoutSeconds": 120,
  "ContextLength": 6144
}
```

Options are validated at startup, so a missing or invalid setting fails when the app starts, not on the first LLM call.

## Design decisions

- **Local model.** Customer e-mails never leave the machine, there is no per-request API cost, and `Temperature = 0` makes results repeatable for testing.
- **Evidence before date.** Small models are bad at date arithmetic. Making the model quote the phrase first and then look it up in a provided calendar turns a reasoning problem into a lookup that code can check.
- **Feedback retry, not a blind retry.** At temperature 0 the same request gives the same wrong answer, so the retry adds the model's previous answer and the specific errors to the conversation.
- **Clean Architecture split.** `Core` has no dependency on the LLM or HTML libraries, so the domain and the validator can be tested without a model.

## Roadmap

- [ ] Mailbox integration (IMAP / Microsoft Graph) in the Worker
- [ ] Labeled eval dataset with per-field accuracy, run on every prompt or model change
- [ ] Route low-confidence or invalid drafts to a human review queue
- [ ] CRM write-back
