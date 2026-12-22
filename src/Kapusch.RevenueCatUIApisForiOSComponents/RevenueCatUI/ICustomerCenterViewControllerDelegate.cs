using Foundation;
using Maui.RevenueCat.iOS;

namespace Kapusch.RevenueCatUI.iOS;

/// <summary>
/// Mirrors RevenueCatUI's <c>CustomerCenterViewControllerDelegate</c>. Every member is optional and is
/// called on the main thread. The native objects are only guaranteed valid for the duration of the call.
/// </summary>
public interface ICustomerCenterViewControllerDelegate
{
	/// <summary>
	/// <c>customerCenterViewController:didInitiateRestoreWithResume:</c>. The restore waits until
	/// <paramref name="resume"/> is answered; the default proceeds immediately.
	/// </summary>
	void RestoreInitiated(CustomerCenterResume resume) => resume.Proceed();

	/// <summary><c>customerCenterViewControllerDidStartRestore:</c></summary>
	void RestoreStarted() { }

	/// <summary><c>customerCenterViewController:didFinishRestoringWithCustomerInfo:</c></summary>
	void RestoreCompleted(RCCustomerInfo customerInfo) { }

	/// <summary><c>customerCenterViewController:didFailRestoringWithError:</c></summary>
	void RestoreFailed(NSError error) { }

	/// <summary><c>customerCenterViewControllerDidShowManageSubscriptions:</c></summary>
	void ManageSubscriptionsShown() { }

	/// <summary><c>customerCenterViewController:didStartRefundRequestForProductId:</c></summary>
	void RefundRequestStarted(string productId) { }

	/// <summary><c>customerCenterViewController:didCompleteRefundRequestForProductId:withStatus:</c></summary>
	void RefundRequestCompleted(string productId, RCRefundRequestStatus status) { }

	/// <summary><c>customerCenterViewController:didCompleteFeedbackSurveyWithOptionId:</c></summary>
	void FeedbackSurveyCompleted(string optionId) { }

	/// <summary><c>customerCenterViewController:didSelectChangePlansWithOptionId:</c></summary>
	void ChangePlansSelected(string optionId) { }

	/// <summary>
	/// <c>customerCenterViewController:didSelectCustomActionWithIdentifier:purchaseIdentifier:</c>.
	/// <paramref name="purchaseId"/> is the product of the purchase on screen, if any.
	/// </summary>
	void CustomActionSelected(string actionId, string? purchaseId) { }

	/// <summary>
	/// <c>customerCenterViewController:didSucceedWithPromotionalOffer:customerInfo:transaction:</c>
	/// </summary>
	void PromotionalOfferSucceeded(string offerId, RCCustomerInfo customerInfo, RCStoreTransaction transaction) { }

	/// <summary>
	/// The Customer Center's close button (<c>customerCenterViewControllerWasDismissed:</c>). The controller
	/// never closes itself; dismiss or remove it here.
	/// </summary>
	void DismissRequested() { }

	/// <summary>
	/// A presented Customer Center is gone, after <see cref="DismissRequested"/> or an interactive swipe
	/// (<c>customerCenterViewControllerWasDismissed:</c>).
	/// </summary>
	void Dismissed() { }
}
