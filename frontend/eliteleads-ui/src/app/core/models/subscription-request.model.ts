export interface SubscriptionRequestDto {
  subscriptionRequestId: number;
  userId: number;
  userFullName: string;
  userEmail: string;
  requestedPlanId: number;
  requestedPlanName: string;
  requestedAgencyName: string | null;
  status: string;
  rejectionReason: string | null;
  createdAt: string;
  reviewedAt: string | null;
}
