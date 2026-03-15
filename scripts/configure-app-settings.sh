#!/bin/bash
# ============================================================================
# configure-app-settings.sh
# Sets Azure Web App configuration for gc-dataexchange-api-webapp-west
#
# Configures BOTH the staging slot and production slot in one run.
# Secrets use --slot-settings so they are SLOT-STICKY (they stay with
# the slot and do NOT swap when you do a staging-to-production swap).
#
# Prerequisites:
#   1. az login (authenticated)
#   2. Key Vault exists with these secrets:
#        - MraDb-ConnectionString--staging / --prod
#        - MraDbReadOnly-ConnectionString--staging / --prod
#        - AzureMonitor-ConnectionString--staging / --prod
#        - Jwt-Authority--staging / --prod
#        - Jwt-Audience--staging / --prod
#        - AzureMonitor-AppId--staging / --prod
#        - AzureMonitor-ApiKey--staging / --prod
#        - Swagger-ApiKey--staging / --prod
#        - AuthDiagnostics-Secret--staging / --prod
#   3. BOTH the production app AND the staging slot have system-assigned
#      managed identities with Key Vault "Get" secret permission
# ============================================================================

RESOURCE_GROUP="gc-mraservices-resgroup-west"
APP_NAME="gc-dataexchange-api-webapp-west"
KEY_VAULT="gc-dataexchange-keyvault"

# ---- Helpers ----

# Slot-sticky settings (secrets) — these do NOT move during a swap
set_slot_sticky() {
  local slot="$1"; shift
  if [[ "$slot" == "production" ]]; then
    az webapp config appsettings set \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      --slot-settings "$@"
  else
    az webapp config appsettings set \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      --slot "$slot" \
      --slot-settings "$@"
  fi
}

# Regular settings — these DO move with the code during a swap
set_settings() {
  local slot="$1"; shift
  if [[ "$slot" == "production" ]]; then
    az webapp config appsettings set \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      --settings "$@"
  else
    az webapp config appsettings set \
      --resource-group "$RESOURCE_GROUP" \
      --name "$APP_NAME" \
      --slot "$slot" \
      --settings "$@"
  fi
}

# ---- Configure a single slot ----
configure_slot() {
  local SLOT="$1"
  local ENV_SUFFIX="$2"  # "--staging" or "--prod"

  echo ""
  echo "========================================"
  echo " Configuring $APP_NAME / $SLOT"
  echo "========================================"

  # ==========================================================================
  # 1. SECRETS — Key Vault References (SLOT-STICKY)
  #    These stay with the slot and do NOT swap.
  # ==========================================================================
  echo ""
  echo "  [1/4] Setting Key Vault references (slot-sticky secrets)..."

  set_slot_sticky "$SLOT" \
    "ConnectionStrings__MraDb=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=MraDb-ConnectionString${ENV_SUFFIX})" \
    "ConnectionStrings__MraDbReadOnly=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=MraDbReadOnly-ConnectionString${ENV_SUFFIX})" \
    "AzureMonitor__ConnectionString=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=AzureMonitor-ConnectionString${ENV_SUFFIX})" \
    "Jwt__Authority=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=Jwt-Authority${ENV_SUFFIX})" \
    "Jwt__Audience=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=Jwt-Audience${ENV_SUFFIX})" \
    "AzureMonitor__AppId=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=AzureMonitor-AppId${ENV_SUFFIX})" \
    "AzureMonitor__ApiKey=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=AzureMonitor-ApiKey${ENV_SUFFIX})" \
    "Swagger__ApiKey=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=Swagger-ApiKey${ENV_SUFFIX})" \
    "AuthDiagnostics__Secret=@Microsoft.KeyVault(VaultName=${KEY_VAULT};SecretName=AuthDiagnostics-Secret${ENV_SUFFIX})"

  # ==========================================================================
  # 2. LOGGING — Non-sensitive (swappable)
  # ==========================================================================
  echo ""
  echo "  [2/4] Setting logging configuration..."

  set_settings "$SLOT" \
    "Logging__LogLevel__Default=Information" \
    "Logging__LogLevel__Microsoft.AspNetCore=Warning" \
    "Serilog__MinimumLevel__Default=Debug" \
    "Serilog__MinimumLevel__Override__Microsoft=Warning" \
    "Serilog__MinimumLevel__Override__Microsoft.Hosting.Lifetime=Debug" \
    "Serilog__WriteTo__0__Name=File" \
    "Serilog__WriteTo__0__Args__path=Logs/gc-dataexchange-api-.log" \
    "Serilog__WriteTo__0__Args__rollingInterval=Day" \
    "Serilog__WriteTo__0__Args__fileSizeLimitBytes=1024" \
    'Serilog__WriteTo__0__Args__outputTemplate={Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {ThreadId} {Message}{NewLine}{Exception}' \
    "Serilog__WriteTo__1__Name=Seq" \
    "Serilog__WriteTo__1__Args__serverUrl=http://localhost:5341" \
    "Serilog__Enrich__0=FromLogContext" \
    "Serilog__Enrich__1=WithMachineName" \
    "Serilog__Properties__ApplicationName=gc-dataexchange-api"

  # ==========================================================================
  # 3. APP SETTINGS — Non-sensitive (swappable)
  # ==========================================================================
  echo ""
  echo "  [3/4] Setting application configuration..."

  set_settings "$SLOT" \
    "AllowedHosts=*" \
    "AllowedOrigins=" \
    "ResponseCache__TtlMinutes=10" \
    "ResponseCache__CachedPaths__0=/health" \
    "ResponseCache__CachedPaths__1=/health/live" \
    "ResponseCache__CachedPaths__2=/health/ready" \
    "Swagger__Enabled=true" \
    "Swagger__UseOAuth2Flow=false" \
    "Swagger__Title=GlassChain Data Exchange API" \
    "Swagger__Version=v1" \
    "AzureMonitor__CloudRoleName=gc-dataexchange-api"

  # ==========================================================================
  # 4. HEALTH CHECKS & RESILIENCE — Non-sensitive (swappable)
  # ==========================================================================
  echo ""
  echo "  [4/4] Setting health check and resilience pipeline configuration..."

  set_settings "$SLOT" \
    "Health__MemoryThresholdMb=512" \
    "Health__SqlLatencyWarningMs=500" \
    "Health__SqlLatencyCriticalMs=2000" \
    "ResiliencePipelines__Default__RateLimiter__PermitLimit=100" \
    "ResiliencePipelines__Default__RateLimiter__WindowSeconds=1" \
    "ResiliencePipelines__Default__RateLimiter__QueueLimit=10" \
    "ResiliencePipelines__Default__Timeout__TotalTimeoutSeconds=90" \
    "ResiliencePipelines__Default__Timeout__AttemptTimeoutSeconds=15" \
    "ResiliencePipelines__Default__Retry__MaxRetryAttempts=5" \
    "ResiliencePipelines__Default__Retry__MedianFirstRetryDelaySeconds=3" \
    "ResiliencePipelines__Default__CircuitBreaker__FailureRatioThreshold=0.5" \
    "ResiliencePipelines__Default__CircuitBreaker__MinimumThroughput=4" \
    "ResiliencePipelines__Default__CircuitBreaker__SamplingDurationSeconds=30" \
    "ResiliencePipelines__Default__CircuitBreaker__BreakDurationSeconds=5" \
    "ResiliencePipelines__Default__Fallback__Message=Currently experiencing an error contacting the service"
}

# ---- Main ----

echo "========================================"
echo " gc-dataexchange-api — Azure App Settings Setup"
echo " Key Vault: $KEY_VAULT"
echo "========================================"

configure_slot "staging"    "--staging"
configure_slot "production" "--prod"

echo ""
echo "========================================"
echo " Both slots configured."
echo ""
echo " Slot-sticky secrets (do NOT swap):"
echo "   - ConnectionStrings__MraDb"
echo "   - ConnectionStrings__MraDbReadOnly"
echo "   - AzureMonitor__ConnectionString"
echo "   - Jwt__Authority"
echo "   - Jwt__Audience"
echo "   - AzureMonitor__AppId"
echo "   - AzureMonitor__ApiKey"
echo "   - Swagger__ApiKey"
echo "   - AuthDiagnostics__Secret"
echo ""
echo " Verify secrets exist in Key Vault: $KEY_VAULT"
echo "   - MraDb-ConnectionString--staging / --prod"
echo "   - MraDbReadOnly-ConnectionString--staging / --prod"
echo "   - AzureMonitor-ConnectionString--staging / --prod"
echo "   - Jwt-Authority--staging / --prod"
echo "   - Jwt-Audience--staging / --prod"
echo "   - AzureMonitor-AppId--staging / --prod"
echo "   - AzureMonitor-ApiKey--staging / --prod"
echo "   - Swagger-ApiKey--staging / --prod"
echo "   - AuthDiagnostics-Secret--staging / --prod"
echo "========================================"
