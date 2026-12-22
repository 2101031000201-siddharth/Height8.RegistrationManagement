(function () {

    const stateDropdown = document.getElementById("StateId");
    const cityDropdown = document.getElementById("CityId");

    if (!(stateDropdown instanceof HTMLSelectElement) ||
        !(cityDropdown instanceof HTMLSelectElement)) {
        return;
    }

    const selectedCityId = cityDropdown.dataset.selectedCity;

    async function loadCities(stateId, cityToSelect) {

        cityDropdown.innerHTML =
            '<option value="">Loading cities...</option>';

        cityDropdown.disabled = true;

        if (!stateId) {
            cityDropdown.innerHTML =
                '<option value="">Select State First</option>';

            cityDropdown.disabled = false;
            return;
        }

        try {
            const response = await fetch(
                `/Account/GetCities?stateId=${encodeURIComponent(stateId)}`
            );

            if (!response.ok) {
                throw new Error("Unable to load cities.");
            }

            const cities = await response.json();

            cityDropdown.innerHTML =
                '<option value="">Select City</option>';

            for (const city of cities) {
                const option = document.createElement("option");

                option.value = String(city.id);
                option.textContent = city.name;

                if (String(city.id) === String(cityToSelect)) {
                    option.selected = true;
                }

                cityDropdown.appendChild(option);
            }

        } catch (error) {
            console.error("Error loading cities:", error);

            cityDropdown.innerHTML =
                '<option value="">Error loading cities</option>';

        } finally {
            cityDropdown.disabled = false;
        }
    }

    stateDropdown.addEventListener("change", function () {
        loadCities(stateDropdown.value, null);
    });

    if (stateDropdown.value) {
        loadCities(stateDropdown.value, selectedCityId);
    }

})();