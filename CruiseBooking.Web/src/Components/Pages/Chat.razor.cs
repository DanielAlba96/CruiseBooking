using CruiseBooking.Components.Shared;
using CruiseBooking.Integrations.Models;
using CruiseBooking.Vms;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace CruiseBooking.Components.Pages;

/// <summary>
/// Proporciona una interfaz de chat en tiempo real con un asistente de IA para asistencia en reservas de cruceros.
/// </summary>
public partial class Chat(IChatClient chatClient, IDialogService dialogService, ISnackbar snackbar, ILogger<Chat> logger) : IAsyncDisposable
{
    const string UnexpectedErrorMessage = "Se ha producido un error que impide continuar con la conversación.";
    const string GreetingMessage = "¡Hola! Bienvenido a Cruceros Marejada. Desde este chat podemos ayudarle a reservar un crucero adaptado a sus necesidades o realizar cambios en sus reservas existentes.";

    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    static readonly DialogOptions ApprovalDialogOptions = new()
    {
        BackdropClick = false,
        CloseOnEscapeKey = false,
        CloseButton = false,
        MaxWidth = MaxWidth.Small,
        FullWidth = true
    };

    readonly IChatClient _chatClient = chatClient;
    readonly IDialogService _dialogService = dialogService;
    readonly ISnackbar _snackbar = snackbar;
    readonly ILogger<Chat> _logger = logger;

    Guid _sessionId;
    readonly List<ChatMessageVm> _messages = [];
    string _input = string.Empty;
    bool _isStreaming;
    CancellationTokenSource? _cts;

    protected override void OnInitialized()
    {
        _sessionId = Guid.NewGuid();
        _messages.Add(new ChatMessageVm { IsUser = false, Content = GreetingMessage });
    }

    async Task OnInputKeyUp(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !e.ShiftKey)
            await SendAsync();
    }

    async Task SendAsync()
    {
        var text = _input?.Trim();
        if (string.IsNullOrEmpty(text) || _isStreaming)
            return;

        _messages.Add(new ChatMessageVm { IsUser = true, Content = text });
        _input = string.Empty;

        await StreamAssistantAsync(text);
    }

    async Task StreamAssistantAsync(string triggerMessage)
    {
        _isStreaming = true;
        try
        {
            var errorReason = await RunStreamAsync(triggerMessage);
            if (errorReason != null)
            {
                _messages.Clear();
                _messages.Add(new ChatMessageVm { IsError = true, Content = errorReason });
                _sessionId = Guid.NewGuid();
            }
        }
        finally
        {
            _isStreaming = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    async Task<string?> RunStreamAsync(string triggerMessage)
    {
        var assistant = new ChatMessageVm { IsUser = false, IsStreaming = true };
        _messages.Add(assistant);
        _cts = new CancellationTokenSource();

        var received = 0;
        string? errorReason = null;
        try
        {
            var options = new ChatOptions { ConversationId = _sessionId.ToString() };
            ChatMessage? next = new(ChatRole.User, triggerMessage);

            while (next is not null)
            {
                ToolApprovalRequestContent? pending = null;

                await foreach (var update in _chatClient.GetStreamingResponseAsync([next], options, _cts.Token))
                {
                    foreach (var content in update.Contents)
                    {
                        switch (content)
                        {
                            case TextContent text:
                                received++;
                                assistant.Content += text.Text;
                                await InvokeAsync(StateHasChanged);
                                break;

                            case ToolApprovalRequestContent approval:
                                pending = approval;
                                break;

                            case ErrorContent error:
                                errorReason = error.ErrorCode == "StreamingError" ? UnexpectedErrorMessage : error.Message;
                                pending = null;
                                _logger.LogError("El asistente devolvió un error (sesión {SessionId}): {Reason}", _sessionId, error.Message);
                                break;
                        }
                    }

                    if (errorReason is not null)
                        break;
                }

                next = null;

                if (pending is not null)
                {
                    var summary = ReadSummary(pending);
                    var approved = summary is not null && await ConfirmApprovalAsync(summary);

                    next = new(ChatRole.User, [pending.CreateResponse(approved)]);
                }
            }

            if (received == 0 && errorReason is null)
            {
                _logger.LogWarning("El stream de chat se cerró sin tokens (sesión {SessionId})", _sessionId);
                assistant.Content = "(sin respuesta)";
                _snackbar.Add("El asistente no respondió. Inténtalo de nuevo.", Severity.Warning);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelado al navegar fuera de la página: sin acción.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en el stream de chat (sesión {SessionId})", _sessionId);
            _snackbar.Add("Error en el chat. Inténtalo de nuevo.", Severity.Error);
        }
        finally
        {
            assistant.IsStreaming = false;
            _cts?.Dispose();
            _cts = null;
            await InvokeAsync(StateHasChanged);
        }

        return errorReason;
    }

    async Task<bool> ConfirmApprovalAsync(ApprovalSummary summary)
    {
        var parameters = new DialogParameters<ApprovalDialog>
        {
            { x => x.Summary, summary }
        };

        var dialog = await _dialogService.ShowAsync<ApprovalDialog>(
            title: ApprovalPresentation.TitleFor(summary),
            parameters: parameters,
            options: ApprovalDialogOptions);

        var result = await dialog.Result;

        return result is { Canceled: false, Data: bool approved } && approved;
    }

    static ApprovalSummary? ReadSummary(ToolApprovalRequestContent request)
    => request.ToolCall is FunctionCallContent { Arguments: { } arguments }
        && arguments.TryGetValue("summary", out var value)
        && value is JsonElement json
            ? json.Deserialize<ApprovalSummary>(JsonOptions)
            : null;

    static string BubbleStyle(ChatMessageVm msg) => msg.IsUser
        ? "max-width: 75%; background: var(--mud-palette-primary); color: var(--mud-palette-primary-text);"
        : "max-width: 75%; background: var(--mud-palette-background-grey);";

    /// <summary>
    /// Limpia la sesion de chat cuando se elimina el componente
    /// </summary>
    public ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        return ValueTask.CompletedTask;
    }
}
