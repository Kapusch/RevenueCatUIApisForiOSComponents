using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CoreFoundation;
using Foundation;
using Maui.RevenueCat.iOS;
using ObjCRuntime;
using UIKit;

namespace Kapusch.RevenueCatUI.iOS;

/// <summary>
/// Creates RevenueCatUI's Customer Center (<c>RCCustomerCenterViewController</c>) and forwards its delegate
/// calls. Configure the core SDK (<c>RCPurchases</c>) first. Main thread only.
/// </summary>
public static unsafe partial class RevenueCatCustomerCenter
{
	private const int RestoreInitiatedEvent = 1;
	private const int RestoreStartedEvent = 2;
	private const int RestoreCompletedEvent = 3;
	private const int RestoreFailedEvent = 4;
	private const int ManageSubscriptionsShownEvent = 5;
	private const int RefundRequestStartedEvent = 6;
	private const int RefundRequestCompletedEvent = 7;
	private const int FeedbackSurveyCompletedEvent = 8;
	private const int ChangePlansSelectedEvent = 9;
	private const int CustomActionSelectedEvent = 10;
	private const int PromotionalOfferSucceededEvent = 11;
	private const int DismissRequestedEvent = 12;
	private const int DismissedEvent = 13;
	private const int ReleasedEvent = 14;

	/// <summary>Creates a Customer Center view controller, to present modally.</summary>
	/// <param name="delegate">Receives the events. Kept alive as long as the controller.</param>
	/// <remarks>
	/// The controller never dismisses itself: handle
	/// <see cref="ICustomerCenterViewControllerDelegate.DismissRequested"/>.
	/// </remarks>
	public static UIViewController CreateViewController(ICustomerCenterViewControllerDelegate @delegate)
	{
		ArgumentNullException.ThrowIfNull(@delegate);
		UIApplication.EnsureUIThread();
		var handle = GCHandle.Alloc(@delegate);
		var controller = CustomerCenterNew(&OnEvent, GCHandle.ToIntPtr(handle));
		if (controller == IntPtr.Zero)
		{
			handle.Free();
			throw new InvalidOperationException("RevenueCatUI did not create a Customer Center.");
		}
		return Runtime.GetNSObject<UIViewController>(controller, owns: true)!;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	private static void OnEvent(IntPtr context, int @event, IntPtr first, IntPtr second, IntPtr third, long token)
	{
		var handle = GCHandle.FromIntPtr(context);
		if (@event == ReleasedEvent)
		{
			handle.Free();
			return;
		}
		var resume = token != 0 ? new CustomerCenterResume(token) : null;
		try
		{
			if (handle.Target is ICustomerCenterViewControllerDelegate target)
				Dispatch(target, @event, first, second, third, resume);
		}
		catch (Exception exception)
		{
			// Nothing may unwind into native code. A failed check must not let a restore through.
			resume?.Cancel();
			Console.Error.WriteLine($"RevenueCatUI Customer Center delegate threw: {exception}");
		}
	}

	private static void Dispatch(
		ICustomerCenterViewControllerDelegate target,
		int @event,
		IntPtr first,
		IntPtr second,
		IntPtr third,
		CustomerCenterResume? resume
	)
	{
		switch (@event)
		{
			case RestoreInitiatedEvent:
				target.RestoreInitiated(resume!);
				break;
			case RestoreStartedEvent:
				target.RestoreStarted();
				break;
			case RestoreCompletedEvent:
				target.RestoreCompleted(RevenueCatPaywall.Get<RCCustomerInfo>(first));
				break;
			case RestoreFailedEvent:
				target.RestoreFailed(RevenueCatPaywall.Get<NSError>(first));
				break;
			case ManageSubscriptionsShownEvent:
				target.ManageSubscriptionsShown();
				break;
			case RefundRequestStartedEvent:
				target.RefundRequestStarted(Text(first));
				break;
			case RefundRequestCompletedEvent:
				target.RefundRequestCompleted(
					Text(first),
					(RCRefundRequestStatus)RevenueCatPaywall.Get<NSNumber>(second).Int64Value
				);
				break;
			case FeedbackSurveyCompletedEvent:
				target.FeedbackSurveyCompleted(Text(first));
				break;
			case ChangePlansSelectedEvent:
				target.ChangePlansSelected(Text(first));
				break;
			case CustomActionSelectedEvent:
				target.CustomActionSelected(Text(first), CFString.FromHandle(second));
				break;
			case PromotionalOfferSucceededEvent:
				target.PromotionalOfferSucceeded(
					Text(third),
					RevenueCatPaywall.Get<RCCustomerInfo>(first),
					RevenueCatPaywall.Get<RCStoreTransaction>(second)
				);
				break;
			case DismissRequestedEvent:
				target.DismissRequested();
				break;
			case DismissedEvent:
				target.Dismissed();
				break;
		}
	}

	private static string Text(IntPtr handle) =>
		CFString.FromHandle(handle) ?? throw new InvalidOperationException("RevenueCatUI sent no identifier.");

	[LibraryImport("__Internal", EntryPoint = "krcui_customer_center_new")]
	private static partial IntPtr CustomerCenterNew(
		delegate* unmanaged[Cdecl]<IntPtr, int, IntPtr, IntPtr, IntPtr, long, void> callback,
		IntPtr context
	);
}
