#!/bin/bash
# ============================================================================
# set-keyvault-secrets.sh
# Creates or updates secrets in gc-dataexchange-keyvault for staging and prod.
#
# These are the secrets referenced by configure-app-settings.sh via
# Key Vault References in the Azure Web App configuration.
#
# Prerequisites:
#   1. az login (authenticated)
#   2. Key Vault Secrets Officer role on gc-dataexchange-keyvault
#      (run assign-keyvault-access.sh if needed)
#
# Usage:
#   ./scripts/set-keyvault-secrets.sh              # interactive — prompts for each value
#   ./scripts/set-keyvault-secrets.sh --defaults   # non-interactive — uses defaults below
#
# Secret naming convention:  <Name>--staging  /  <Name>--prod
# The secret names match exactly what configure-app-settings.sh expects in its Key Vault references.

# Typical workflow:
# ./scripts/assign-keyvault-access.sh — get access
# ./scripts/set-keyvault-secrets.sh — populate secrets
# ./scripts/configure-app-settings.sh — wire the web app to them
# ============================================================================

KEY_VAULT="gc-dataexchange-keyvault"

# ---------- defaults (edit these to match your environments) ----------
# ---------- REMOVE values (not keys) before checking in to repo! ----------
DEFAULT_MRA_DB_STAGING=""
DEFAULT_MRA_DB_PROD=""
DEFAULT_MRA_DB_READONLY_STAGING=""
DEFAULT_MRA_DB_READONLY_PROD=""
DEFAULT_AZUREMONITOR_CONNSTR_STAGING=""
DEFAULT_AZUREMONITOR_CONNSTR_PROD=""
DEFAULT_JWT_AUTHORITY_STAGING=""
DEFAULT_JWT_AUTHORITY_PROD=""
DEFAULT_JWT_AUDIENCE_STAGING=""
DEFAULT_JWT_AUDIENCE_PROD=""
DEFAULT_AZUREMONITOR_APPID_STAGING=""
DEFAULT_AZUREMONITOR_APPID_PROD=""
DEFAULT_AZUREMONITOR_APIKEY_STAGING=""
DEFAULT_AZUREMONITOR_APIKEY_PROD=""
DEFAULT_SWAGGER_APIKEY_STAGING=""
DEFAULT_SWAGGER_APIKEY_PROD=""
DEFAULT_AUTHDIAGNOSTICS_SECRET_STAGING=""
DEFAULT_AUTHDIAGNOSTICS_SECRET_PROD=""

# ---------- helpers ----------

prompt_or_default() {
  local label="$1"
  local default_val="$2"
  local result

  if [[ "$MODE" == "--defaults" ]]; then
    echo "$default_val"
    return
  fi

  echo "" >&2
  echo "  $label" >&2
  if [[ -n "$default_val" ]]; then
    echo "  [Enter to keep current default]" >&2
  else
    echo "  [Enter to skip — existing secret preserved]" >&2
  fi
  read -r -p "  > " result
  echo "${result:-$default_val}"
}

set_secret() {
  local name="$1"
  local value="$2"
  if [[ -z "$value" ]]; then
    echo "  Skipped: $name (no value — existing secret preserved)"
    return
  fi
  az keyvault secret set \
    --vault-name "$KEY_VAULT" \
    --name "$name" \
    --value "$value" \
    --output none
  echo "  Set: $name"
}

# ---------- main ----------

MODE="${1:-}"

echo "========================================"
echo " gc-dataexchange-keyvault — Secret Setup"
echo " Vault: $KEY_VAULT"
echo "========================================"

# Verify vault is accessible
echo ""
echo "  Verifying vault access..."
az keyvault show --name "$KEY_VAULT" --output none 2>/dev/null
if [[ $? -ne 0 ]]; then
  echo "  ERROR: Cannot access '$KEY_VAULT'. Run 'az login' and/or 'assign-keyvault-access.sh'."
  exit 1
fi
echo "  Vault accessible."

# ---------- Collect values ----------
echo ""
echo "--- Staging secrets ---"
MRA_DB_STAGING=$(prompt_or_default           "MraDb-ConnectionString--staging (west write)" "$DEFAULT_MRA_DB_STAGING")
MRA_DB_READONLY_STAGING=$(prompt_or_default  "MraDbReadOnly-ConnectionString--staging (east read replica)" "$DEFAULT_MRA_DB_READONLY_STAGING")
AZUREMONITOR_CONNSTR_STAGING=$(prompt_or_default "AzureMonitor-ConnectionString--staging" "$DEFAULT_AZUREMONITOR_CONNSTR_STAGING")
JWT_AUTHORITY_STAGING=$(prompt_or_default    "Jwt-Authority--staging (gc-auth-svc staging URL)" "$DEFAULT_JWT_AUTHORITY_STAGING")
JWT_AUDIENCE_STAGING=$(prompt_or_default     "Jwt-Audience--staging" "$DEFAULT_JWT_AUDIENCE_STAGING")
AZUREMONITOR_APPID_STAGING=$(prompt_or_default  "AzureMonitor-AppId--staging" "$DEFAULT_AZUREMONITOR_APPID_STAGING")
AZUREMONITOR_APIKEY_STAGING=$(prompt_or_default "AzureMonitor-ApiKey--staging" "$DEFAULT_AZUREMONITOR_APIKEY_STAGING")
SWAGGER_APIKEY_STAGING=$(prompt_or_default   "Swagger-ApiKey--staging" "$DEFAULT_SWAGGER_APIKEY_STAGING")
AUTHDIAGNOSTICS_SECRET_STAGING=$(prompt_or_default "AuthDiagnostics-Secret--staging (X-Debug-Auth header)" "$DEFAULT_AUTHDIAGNOSTICS_SECRET_STAGING")

echo ""
echo "--- Production secrets ---"
MRA_DB_PROD=$(prompt_or_default           "MraDb-ConnectionString--prod (west write)" "$DEFAULT_MRA_DB_PROD")
MRA_DB_READONLY_PROD=$(prompt_or_default  "MraDbReadOnly-ConnectionString--prod (east read replica)" "$DEFAULT_MRA_DB_READONLY_PROD")
AZUREMONITOR_CONNSTR_PROD=$(prompt_or_default "AzureMonitor-ConnectionString--prod" "$DEFAULT_AZUREMONITOR_CONNSTR_PROD")
JWT_AUTHORITY_PROD=$(prompt_or_default    "Jwt-Authority--prod (gc-auth-svc prod URL)" "$DEFAULT_JWT_AUTHORITY_PROD")
JWT_AUDIENCE_PROD=$(prompt_or_default     "Jwt-Audience--prod" "$DEFAULT_JWT_AUDIENCE_PROD")
AZUREMONITOR_APPID_PROD=$(prompt_or_default  "AzureMonitor-AppId--prod" "$DEFAULT_AZUREMONITOR_APPID_PROD")
AZUREMONITOR_APIKEY_PROD=$(prompt_or_default "AzureMonitor-ApiKey--prod" "$DEFAULT_AZUREMONITOR_APIKEY_PROD")
SWAGGER_APIKEY_PROD=$(prompt_or_default   "Swagger-ApiKey--prod" "$DEFAULT_SWAGGER_APIKEY_PROD")
AUTHDIAGNOSTICS_SECRET_PROD=$(prompt_or_default "AuthDiagnostics-Secret--prod (X-Debug-Auth header)" "$DEFAULT_AUTHDIAGNOSTICS_SECRET_PROD")

# ---------- Write to Key Vault ----------
echo ""
echo "Setting staging secrets..."
set_secret "MraDb-ConnectionString--staging"         "$MRA_DB_STAGING"
set_secret "MraDbReadOnly-ConnectionString--staging"  "$MRA_DB_READONLY_STAGING"
set_secret "AzureMonitor-ConnectionString--staging"  "$AZUREMONITOR_CONNSTR_STAGING"
set_secret "Jwt-Authority--staging"                  "$JWT_AUTHORITY_STAGING"
set_secret "Jwt-Audience--staging"                   "$JWT_AUDIENCE_STAGING"
set_secret "AzureMonitor-AppId--staging"             "$AZUREMONITOR_APPID_STAGING"
set_secret "AzureMonitor-ApiKey--staging"            "$AZUREMONITOR_APIKEY_STAGING"
set_secret "Swagger-ApiKey--staging"                 "$SWAGGER_APIKEY_STAGING"
set_secret "AuthDiagnostics-Secret--staging"         "$AUTHDIAGNOSTICS_SECRET_STAGING"

echo ""
echo "Setting production secrets..."
set_secret "MraDb-ConnectionString--prod"         "$MRA_DB_PROD"
set_secret "MraDbReadOnly-ConnectionString--prod"  "$MRA_DB_READONLY_PROD"
set_secret "AzureMonitor-ConnectionString--prod"  "$AZUREMONITOR_CONNSTR_PROD"
set_secret "Jwt-Authority--prod"                  "$JWT_AUTHORITY_PROD"
set_secret "Jwt-Audience--prod"                   "$JWT_AUDIENCE_PROD"
set_secret "AzureMonitor-AppId--prod"             "$AZUREMONITOR_APPID_PROD"
set_secret "AzureMonitor-ApiKey--prod"            "$AZUREMONITOR_APIKEY_PROD"
set_secret "Swagger-ApiKey--prod"                 "$SWAGGER_APIKEY_PROD"
set_secret "AuthDiagnostics-Secret--prod"         "$AUTHDIAGNOSTICS_SECRET_PROD"

# ---------- Verify ----------
echo ""
echo "========================================"
echo " Done. Current secrets in $KEY_VAULT:"
echo "========================================"
az keyvault secret list --vault-name "$KEY_VAULT" --query "sort_by([].{Name:name, Updated:attributes.updated}, &Name)" -o table
