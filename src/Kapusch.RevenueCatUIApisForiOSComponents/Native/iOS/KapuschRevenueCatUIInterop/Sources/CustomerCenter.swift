import Foundation
import ObjectiveC
import RevenueCat
import RevenueCatUI
import UIKit

/// Receives every `CustomerCenterViewControllerDelegate` call, as one C callback.
/// `first`, `second` and `third` are unretained Objective-C objects that are valid only during the call.
/// `token` is non-zero for the event that waits for `krcui_resume`.
public typealias KrcuiCustomerCenterEventCallback = @convention(c) (
    _ context: UnsafeMutableRawPointer?,
    _ event: Int32,
    _ first: UnsafeMutableRawPointer?,
    _ second: UnsafeMutableRawPointer?,
    _ third: UnsafeMutableRawPointer?,
    _ token: Int64
) -> Void

// Keep in sync with include/KapuschRevenueCatUIInterop.h.
private enum Event: Int32 {
    case restoreInitiated = 1
    case restoreStarted = 2
    case restoreCompleted = 3
    case restoreFailed = 4
    case manageSubscriptionsShown = 5
    case refundRequestStarted = 6
    case refundRequestCompleted = 7
    case feedbackSurveyCompleted = 8
    case changePlansSelected = 9
    case customActionSelected = 10
    case promotionalOfferSucceeded = 11
    case dismissRequested = 12
    case dismissed = 13
    case released = 14
}

private var forwarderKey: UInt8 = 0

/// Forwards delegate calls to the C callback. The controller's delegate is weak, so the controller
/// keeps its forwarder alive through an associated object.
private final class Forwarder: NSObject, CustomerCenterViewControllerDelegate {
    private let callback: KrcuiCustomerCenterEventCallback
    private let context: UnsafeMutableRawPointer?

    init(callback: @escaping KrcuiCustomerCenterEventCallback, context: UnsafeMutableRawPointer?) {
        self.callback = callback
        self.context = context
    }

    deinit {
        callback(context, Event.released.rawValue, nil, nil, nil, 0)
    }

    private func emit(_ event: Event,
                      _ first: AnyObject? = nil,
                      _ second: AnyObject? = nil,
                      _ third: AnyObject? = nil,
                      token: Int64 = 0) {
        withExtendedLifetime((first, second, third)) {
            callback(context, event.rawValue, object(first), object(second), object(third), token)
        }
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didInitiateRestoreWith resume: @escaping (Bool) -> Void) {
        emit(.restoreInitiated, token: ResumeStore.shared.add(resume))
    }

    func customerCenterViewControllerDidStartRestore(_ controller: CustomerCenterViewController) {
        emit(.restoreStarted)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didFinishRestoringWith customerInfo: CustomerInfo) {
        emit(.restoreCompleted, customerInfo)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didFailRestoringWith error: NSError) {
        emit(.restoreFailed, error)
    }

    func customerCenterViewControllerDidShowManageSubscriptions(_ controller: CustomerCenterViewController) {
        emit(.manageSubscriptionsShown)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didStartRefundRequestFor productId: String) {
        emit(.refundRequestStarted, productId as NSString)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didCompleteRefundRequestFor productId: String,
                                      with status: RefundRequestStatus) {
        emit(.refundRequestCompleted, productId as NSString, NSNumber(value: status.rawValue))
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didCompleteFeedbackSurveyWith optionId: String) {
        emit(.feedbackSurveyCompleted, optionId as NSString)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didSelectChangePlansWith optionId: String) {
        emit(.changePlansSelected, optionId as NSString)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didSelectCustomActionWith actionIdentifier: String,
                                      purchaseIdentifier: String?) {
        emit(.customActionSelected, actionIdentifier as NSString, purchaseIdentifier as NSString?)
    }

    func customerCenterViewController(_ controller: CustomerCenterViewController,
                                      didSucceedWithPromotionalOffer offerId: String,
                                      customerInfo: CustomerInfo,
                                      transaction: StoreTransaction) {
        emit(.promotionalOfferSucceeded, customerInfo, transaction, offerId as NSString)
    }

    // RevenueCatUI makes this one call for its close button, which leaves closing to the delegate, and
    // again once a presented controller is gone.
    func customerCenterViewControllerWasDismissed(_ controller: CustomerCenterViewController) {
        emit(controller.isBeingDismissed ? .dismissed : .dismissRequested)
    }

    func attach(to controller: CustomerCenterViewController) {
        objc_setAssociatedObject(controller, &forwarderKey, self, .OBJC_ASSOCIATION_RETAIN_NONATOMIC)
    }
}

/// Creates a `CustomerCenterViewController`. Main thread only.
/// Returns a +1 retained controller, or NULL when the callback is missing.
@_cdecl("krcui_customer_center_new")
public func customerCenterNew(_ callback: KrcuiCustomerCenterEventCallback?,
                              _ context: UnsafeMutableRawPointer?) -> UnsafeMutableRawPointer? {
    guard let callback else { return nil }
    let forwarder = Forwarder(callback: callback, context: context)
    let controller = CustomerCenterViewController(delegate: forwarder)
    forwarder.attach(to: controller)
    return Unmanaged.passRetained(controller).toOpaque()
}
