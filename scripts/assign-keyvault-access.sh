#!/bin/bash
# ============================================================================
# assign-keyvault-access.sh
# Assigns the Key Vault Secrets Officer role to the current az login user
# on gc-dataexchange-keyvault, then verifies access.
#
# Prerequisites:
#   1. az login (authenticated)
#   2. You must have Owner or User Access Administrator on the Key Vault
#      (or on the resource group) to create role assignments.
#
# Usage:
#   ./scripts/assign-keyvault-access.sh
# ============================================================================

KEY_VAULT="gc-dataexchange-keyvault"

echo "========================================"
echo " Key Vault Role Assignment"
echo " Vault: $KEY_VAULT"
echo "========================================"

# ---- Get current user ----
echo ""
echo "  Resolving current user..."
CURRENT_USER=$(az ad signed-in-user show --query id -o tsv 2>/dev/null)
if [[ -z "$CURRENT_USER" ]]; then
  echo "  ERROR: Could not resolve signed-in user. Run 'az login' first."
  exit 1
fi
echo "  User object ID: $CURRENT_USER"

# ---- Get Key Vault resource ID ----
echo ""
echo "  Resolving Key Vault resource ID..."
VAULT_ID=$(az keyvault show --name "$KEY_VAULT" --query id -o tsv 2>/dev/null)
if [[ -z "$VAULT_ID" ]]; then
  echo "  ERROR: Key Vault '$KEY_VAULT' not found or not accessible."
  exit 1
fi
echo "  Vault resource ID: $VAULT_ID"

# ---- Check whether vault uses RBAC or Access Policies ----
echo ""
RBAC_ENABLED=$(az keyvault show --name "$KEY_VAULT" --query "properties.enableRbacAuthorization" -o tsv 2>/dev/null)
if [[ "$RBAC_ENABLED" != "true" ]]; then
  echo "  WARNING: This vault uses Access Policies, not RBAC."
  echo "  RBAC role assignment will have no effect."
  echo "  Grant access instead via: Azure Portal → Key Vault → Access Policies"
  exit 1
fi
echo "  Vault authorization model: RBAC"

# ---- Assign Key Vault Secrets Officer ----
echo ""
echo "  Assigning 'Key Vault Secrets Officer'..."
az role assignment create \
  --role "Key Vault Secrets Officer" \
  --assignee "$CURRENT_USER" \
  --scope "$VAULT_ID" \
  --output none

if [[ $? -ne 0 ]]; then
  echo "  ERROR: Role assignment failed. You may not have sufficient permissions."
  echo "  Ask your Azure admin to grant you 'Key Vault Secrets Officer' on $KEY_VAULT."
  exit 1
fi
echo "  Role assigned."

# ---- Verify ----
echo ""
echo "  Verifying access (listing secrets)..."
echo "  Note: RBAC changes can take up to 60 seconds to propagate."
sleep 5
az keyvault secret list --vault-name "$KEY_VAULT" --query "[].name" -o tsv 2>/dev/null
if [[ $? -eq 0 ]]; then
  echo ""
  echo "========================================"
  echo " Access confirmed."
  echo " You can now run: ./scripts/configure-app-settings.sh"
  echo "========================================"
else
  echo ""
  echo "  Access not yet active — RBAC may still be propagating."
  echo "  Wait 30–60 seconds and retry:"
  echo "    az keyvault secret list --vault-name $KEY_VAULT"
fi
