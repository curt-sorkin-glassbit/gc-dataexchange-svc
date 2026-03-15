#!/bin/bash
# ============================================================================
# assign-webapp-keyvault-access.sh
# Enables system-assigned managed identity on gc-dataexchange-api-webapp-west
# (production and staging slots) and grants each identity the
# "Key Vault Secrets User" role on gc-dataexchange-keyvault.
#
# This is required for the web app to resolve
#   @Microsoft.KeyVault(VaultName=...;SecretName=...) references
# in its App Settings at runtime.
#
# Prerequisites:
#   1. az login (authenticated)
#   2. You have Owner or User Access Administrator on the resource group
#      (needed to create role assignments)
#
# Usage:
#   ./scripts/assign-webapp-keyvault-access.sh
# ============================================================================

RESOURCE_GROUP="gc-mraservices-resgroup-west"
APP_NAME="gc-dataexchange-api-webapp-west"
KEY_VAULT="gc-dataexchange-keyvault"
ROLE="Key Vault Secrets User"

echo "========================================"
echo " gc-dataexchange-api — Web App Key Vault Access Setup"
echo " App:       $APP_NAME"
echo " Key Vault: $KEY_VAULT"
echo "========================================"

# Resolve Key Vault resource ID
echo ""
echo "Resolving Key Vault resource ID..."
KV_ID=$(az keyvault show \
  --name "$KEY_VAULT" \
  --resource-group "$RESOURCE_GROUP" \
  --query id --output tsv 2>/dev/null)

if [[ -z "$KV_ID" ]]; then
  echo "ERROR: Could not find Key Vault '$KEY_VAULT' in resource group '$RESOURCE_GROUP'."
  echo "       Verify the vault name and that you are logged in to the correct subscription."
  exit 1
fi
echo "  Key Vault ID: $KV_ID"

# ---- Helper: enable identity + assign role for one slot ----
configure_slot_identity() {
  local SLOT_LABEL="$1"   # "production" or "staging"
  local SLOT_ARG="$2"     # "" (empty for production) or "--slot staging"

  echo ""
  echo "========================================"
  echo " Slot: $SLOT_LABEL"
  echo "========================================"

  # 1. Enable system-assigned managed identity
  echo ""
  echo "  [1/3] Enabling system-assigned managed identity..."
  if [[ -z "$SLOT_ARG" ]]; then
    PRINCIPAL_ID=$(az webapp identity assign \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      --query principalId --output tsv)
  else
    PRINCIPAL_ID=$(az webapp identity assign \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      $SLOT_ARG \
      --query principalId --output tsv)
  fi

  if [[ -z "$PRINCIPAL_ID" ]]; then
    echo "  ERROR: Failed to enable managed identity for $SLOT_LABEL slot."
    return 1
  fi
  echo "  Principal ID: $PRINCIPAL_ID"

  # 2. Assign Key Vault Secrets User role
  echo ""
  echo "  [2/3] Assigning '$ROLE' on $KEY_VAULT..."
  az role assignment create \
    --role "$ROLE" \
    --assignee-object-id "$PRINCIPAL_ID" \
    --assignee-principal-type ServicePrincipal \
    --scope "$KV_ID" \
    --output none

  if [[ $? -ne 0 ]]; then
    echo "  WARNING: Role assignment may have failed or already exists."
  else
    echo "  Role assigned."
  fi

  # 3. Verify
  echo ""
  echo "  [3/3] Verifying role assignment..."
  az role assignment list \
    --assignee "$PRINCIPAL_ID" \
    --scope "$KV_ID" \
    --query "[].{Role:roleDefinitionName, Principal:principalId}" \
    --output table
}

# ---- Configure both slots ----
configure_slot_identity "production" ""
configure_slot_identity "staging"    "--slot staging"

echo ""
echo "========================================"
echo " Done."
echo ""
echo " Both identities now have '$ROLE' on $KEY_VAULT."
echo " The web app can resolve @Microsoft.KeyVault(...) references"
echo " in its App Settings automatically."
echo ""
echo " NOTE: It can take a few minutes for Azure to propagate"
echo "       the role assignment. If secrets show as 'Invalid'"
echo "       in the portal, wait ~2 minutes and refresh."
echo "========================================"
