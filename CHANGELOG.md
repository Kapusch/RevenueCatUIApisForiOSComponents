# Changelog

## 1.1.0 (2026-12-22)

- Customer Center: `RevenueCatCustomerCenter.CreateViewController` creates RevenueCatUI's
  `CustomerCenterViewController` and forwards its delegate to
  `ICustomerCenterViewControllerDelegate`, including the restore hook that waits for an answer.
- RevenueCatUI stays at 5.83.1.

## 1.0.0 (2026-11-02)

- First release: RevenueCatUI 5.83.1 paywall view controller with its delegate,
  purchase/restore resume hooks, offering updates and custom variables.
- Requires `Kebechet.Maui.RevenueCat.iOS` 5.83.1.x, which ships the matching
  RevenueCat.framework.
