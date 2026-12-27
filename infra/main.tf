terraform {
  required_version = "~> 1.17"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 5.16"
    }
  }

  # The storage account name is passed at init: -backend-config="storage_account_name=..."
  backend "azurerm" {
    container_name   = "mapsandweather"
    key              = "terraform.tfstate"
    use_azuread_auth = true
  }
}

provider "azurerm" {
  features {}

  # The deployment identity only has access to one resource group, so it can't register providers.
  # bootstrap.sh does that instead.
  resource_provider_registrations = "none"
}

# Created by bootstrap.sh, which gives the deployment identity access to it and nothing else.
data "azurerm_resource_group" "main" {
  name = var.resource_group_name
}

locals {
  # Web app names are shared by everyone on Azure, so add a suffix that is fixed for this resource group.
  app_name = "mapsandweather-${substr(sha1(lower(data.azurerm_resource_group.main.id)), 0, 6)}"
}

resource "azurerm_service_plan" "main" {
  name                = "plan-mapsandweather"
  resource_group_name = data.azurerm_resource_group.main.name
  location            = "westus3" # This subscription has no free-tier quota in the resource group's region, Central US.
  os_type             = "Linux"
  sku_name            = "F1" # Free. Deliberately not a variable.
}

resource "azurerm_linux_web_app" "main" {
  name                = local.app_name
  resource_group_name = data.azurerm_resource_group.main.name
  location            = azurerm_service_plan.main.location
  service_plan_id     = azurerm_service_plan.main.id
  https_only          = true

  # Deployments sign in through Azure, so password publishing stays off.
  ftp_publish_basic_authentication_enabled       = false
  webdeploy_publish_basic_authentication_enabled = false

  site_config {
    always_on           = false # Not available on F1.
    ftps_state          = "Disabled"
    minimum_tls_version = "1.2"

    application_stack {
      dotnet_version = "10.0"
    }
  }

  app_settings = {
    GoogleAPIKey = var.google_api_key
    # Azure handles HTTPS in front of the app. This lets the app see the original scheme and visitor IP.
    ASPNETCORE_FORWARDEDHEADERS_ENABLED = "true"
    # The workflow uploads a finished build.
    SCM_DO_BUILD_DURING_DEPLOYMENT = "false"
  }
}
