namespace Ecourier;

/// <summary>Webhook event kinds recognised by this SDK.</summary>
public enum WebhookEventType
{
    /// <summary>Document created for sending. The event <c>Document.Send.Created</c>.</summary>
    DocumentSendCreated,

    /// <summary>Document successfully delivered. The event <c>Document.Send.Delivered</c>.</summary>
    DocumentSendDelivered,

    /// <summary>Document failed to deliver. The event <c>Document.Send.Failed</c>.</summary>
    DocumentSendFailed,

    /// <summary>Document received. The event <c>Document.Receive.Created</c>.</summary>
    DocumentReceiveCreated,

    /// <summary>Document ready for processing. The event <c>Document.Receive.Ready</c>.</summary>
    DocumentReceiveReady,

    /// <summary>Document delivered. The event <c>Document.Receive.Delivered</c>.</summary>
    DocumentReceiveDelivered,

    /// <summary>
    /// An event type this version of the SDK does not know. <see cref="UnknownWebhook.EventName"/> has it as the API
    /// sent it.
    /// </summary>
    Unknown,
}
