variable "resource_group_name" {
  description = "Existing resource group to deploy into."
  type        = string
  default     = "rg-mapsandweather"
}

variable "google_api_key" {
  description = "Google Maps key. Visible to visitors in the page, so restrict it by website in Google Cloud."
  type        = string
  sensitive   = true

  validation {
    condition     = length(trimspace(var.google_api_key)) > 0
    error_message = "Set the GOOGLE_API_KEY secret in GitHub."
  }
}
