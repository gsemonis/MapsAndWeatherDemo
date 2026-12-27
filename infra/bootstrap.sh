#!/usr/bin/env bash
# One-time setup so GitHub Actions can deploy to Azure. Safe to run again.
# Creates a resource group for the app, and an identity that only master can use. It can manage that
# group and read this project's Terraform state, nothing else. Then stores what the workflow needs in GitHub.
#
# State lives in its own resource group, in a storage account shared by your projects with one container
# Needs: az login, gh auth login.
set -euo pipefail
cd "$(dirname "$0")"

location="${LOCATION:-centralus}"
group="rg-mapsandweather"
state_group="rg-tfstate"
identity="github-mapsandweather"
repo=$(gh repo view --json nameWithOwner --jq .nameWithOwner)
subscription=$(az account show --query id -o tsv)
tenant=$(az account show --query tenantId -o tsv)
storage="sttfstate$(printf %s "$subscription" | sha1sum | cut -c1-8)"

echo "Azure subscription: $(az account show --query name -o tsv)"
echo "GitHub repo:        $repo"
echo "Location:           $location"
read -r -p "Set up deployment with these? [y/N] " answer
[[ "$answer" == [yY] ]] || exit 1

az provider register --namespace Microsoft.Web --wait
az provider register --namespace Microsoft.Storage --wait

echo "Resource groups and state storage..."
for name in "$group" "$state_group"; do
    [[ $(az group exists --name "$name") == true ]] || az group create --name "$name" --location "$location" --output none
done
group_id=$(az group show --name "$group" --query id -o tsv)
if [[ -z $(az storage account list --resource-group "$state_group" --query "[?name=='$storage'].name" -o tsv) ]]; then
    az storage account create --name "$storage" --resource-group "$state_group" --location "$location" \
        --sku Standard_LRS --kind StorageV2 --min-tls-version TLS1_2 \
        --allow-blob-public-access false --allow-shared-key-access false --output none
fi
storage_id=$(az storage account show --name "$storage" --resource-group "$state_group" --query id -o tsv)
# Keep earlier versions of each state file, so a bad write can be undone.
az storage account blob-service-properties update --account-name "$storage" --resource-group "$state_group" \
    --enable-versioning true --output none
for name in mapsandweather langtutor; do
    az storage container-rm create --storage-account "$storage" --resource-group "$state_group" --name "$name" --output none
done

echo "Deployment identity..."
# --display-name would also match longer names that start the same way, so filter for the exact name.
client_id=$(az ad app list --filter "displayName eq '$identity'" --query '[].appId' -o tsv)
if [[ "$client_id" == *$'\n'* ]]; then
    echo "More than one Entra app is named $identity. Remove or rename the extras, then run this again."
    exit 1
fi
[[ -n "$client_id" ]] || client_id=$(az ad app create --display-name "$identity" --query appId -o tsv)
principal_id=$(az ad sp list --filter "appId eq '$client_id'" --query '[0].id' -o tsv)
[[ -n "$principal_id" ]] || principal_id=$(az ad sp create --id "$client_id" --query id -o tsv)

if [[ -z $(az ad app federated-credential list --id "$client_id" --query "[?name=='github-master'].name" -o tsv) ]]; then
    az ad app federated-credential create --id "$client_id" --output none --parameters "{
        \"name\": \"github-master\",
        \"issuer\": \"https://token.actions.githubusercontent.com\",
        \"subject\": \"repo:$repo:ref:refs/heads/master\",
        \"audiences\": [\"api://AzureADTokenExchange\"]
    }"
fi

grant() {
    az role assignment create --assignee-object-id "$1" --assignee-principal-type "$2" \
        --role "$3" --scope "$4" --output none
}
grant "$principal_id" ServicePrincipal "Contributor" "$group_id"
grant "$principal_id" ServicePrincipal "Storage Blob Data Contributor" "$storage_id/blobServices/default/containers/mapsandweather"
grant "$(az ad signed-in-user show --query id -o tsv)" User "Storage Blob Data Contributor" "$storage_id"

echo "GitHub settings..."
gh variable set AZURE_CLIENT_ID --repo "$repo" --body "$client_id"
gh variable set AZURE_TENANT_ID --repo "$repo" --body "$tenant"
gh variable set AZURE_SUBSCRIPTION_ID --repo "$repo" --body "$subscription"
gh variable set TF_STATE_STORAGE_ACCOUNT --repo "$repo" --body "$storage"
if gh secret list --repo "$repo" --json name --jq '.[].name' | grep -qx GOOGLE_API_KEY; then
    echo "GOOGLE_API_KEY is already set in GitHub; leaving it alone."
else
    read -r -s -p "Google Maps API key (hidden): " key; echo
    [[ -n "$key" ]] || { echo "No key given. Run this again when you have it."; exit 1; }
    printf %s "$key" | gh secret set GOOGLE_API_KEY --repo "$repo"
fi

echo "Done. Push to master to deploy."
echo "State storage account: $storage"
