document.addEventListener("DOMContentLoaded", function () {

    const aiContainer = document.getElementById("recipe-ai");

    if (!aiContainer) {
        return;
    }

    const form = aiContainer.closest("form");

    const button = document.getElementById("suggestAiButton");
    const message = document.getElementById("aiMessage");
    const suggestions = document.getElementById("aiSuggestions");

    const suggestedTags = document.getElementById("suggestedTags");
    const suggestedCategories = document.getElementById("suggestedCategories");

    const titleInput = document.getElementById("Title");
    const ingredientsInput = document.getElementById("IngredientsText");
    const categorySelect = document.getElementById("CategoryId");
    const tagsInput = document.getElementById("TagsText");

    const token = form.querySelector(
        'input[name="__RequestVerificationToken"]'
    );

    const url = aiContainer.dataset.url;

    function showMessage(text, type) {
        message.textContent = text;
        message.className = "mt-2 text-" + type;
    }

    function getCurrentTags() {
        return tagsInput.value
            .split(",")
            .map(tag => tag.trim())
            .filter(tag => tag !== "");
    }

    function renderTags(tags) {
        suggestedTags.replaceChildren();

        tags.forEach((tag, index) => {

            const wrapper = document.createElement("div");
            wrapper.className = "form-check";

            const checkbox = document.createElement("input");

            checkbox.type = "checkbox";
            checkbox.className = "form-check-input";
            checkbox.id = "aiTag" + index;
            checkbox.value = tag;

            checkbox.checked = getCurrentTags().some(
                value => value.toLowerCase() === tag.toLowerCase()
            );

            const label = document.createElement("label");

            label.className = "form-check-label";
            label.htmlFor = checkbox.id;
            label.textContent = tag;

            checkbox.addEventListener("change", function () {

                let currentTags = getCurrentTags();

                if (checkbox.checked) {

                    const exists = currentTags.some(
                        value => value.toLowerCase() === tag.toLowerCase()
                    );

                    if (!exists) {
                        currentTags.push(tag);
                    }
                }
                else {
                    currentTags = currentTags.filter(
                        value => value.toLowerCase() !== tag.toLowerCase()
                    );
                }

                tagsInput.value = currentTags.join(", ");
            });

            wrapper.appendChild(checkbox);
            wrapper.appendChild(label);

            suggestedTags.appendChild(wrapper);
        });
    }

    function renderCategories(categoryIds) {
        suggestedCategories.replaceChildren();

        categoryIds.forEach(id => {

            const option = Array.from(categorySelect.options)
                .find(option => option.value === String(id));

            if (!option) {
                return;
            }

            const button = document.createElement("button");

            button.type = "button";
            button.className = "btn btn-sm btn-outline-primary me-2 mb-2";
            button.textContent = option.textContent;

            button.addEventListener("click", function () {
                categorySelect.value = option.value;
            });

            suggestedCategories.appendChild(button);
        });
    }

    tagsInput.addEventListener("input", function () {

        const currentTags = getCurrentTags();

        suggestedTags
            .querySelectorAll('input[type="checkbox"]')
            .forEach(checkbox => {

                checkbox.checked = currentTags.some(
                    tag => tag.toLowerCase() ===
                        checkbox.value.toLowerCase()
                );
            });
    });

    button.addEventListener("click", async function () {

        const title = titleInput.value.trim();
        const ingredients = ingredientsInput.value.trim();

        if (!title || !ingredients) {
            showMessage(
                "Completează titlul și lista de ingrediente.",
                "danger"
            );
            return;
        }

        if (!token) {
            showMessage(
                "Cererea nu a putut fi autorizată.",
                "danger"
            );
            return;
        }

        button.disabled = true;
        button.textContent = "Se generează sugestiile...";

        suggestions.hidden = true;

        showMessage("Se analizează rețeta...", "muted");

        try {
            const response = await fetch(url, {
                method: "POST",
                body: new URLSearchParams({
                    title: title,
                    ingredients: ingredients,
                    __RequestVerificationToken: token.value
                })
            });

            if (response.redirected) {
                showMessage(
                    "Autentifică-te din nou pentru a utiliza serviciul AI.",
                    "danger"
                );
                return;
            }

            if (!response.headers.get("content-type")?.includes("application/json")) {
                showMessage(
                    "Cererea nu a putut fi procesată.",
                    "danger"
                );
                return;
            }

            const result = await response.json();

            if (!response.ok) {
                showMessage(
                    result.message || "Sugestiile AI nu sunt disponibile.",
                    "danger"
                );
                return;
            }

            if (title !== titleInput.value.trim() ||
                ingredients !== ingredientsInput.value.trim()) {
                showMessage(
                    "Datele rețetei s-au modificat. Generează sugestii noi.",
                    "warning"
                );
                return;
            }

            renderTags(result.tags);
            renderCategories(result.categoryIds);

            suggestions.hidden = false;

            showMessage(
                "Sugestiile au fost generate cu succes.",
                "success"
            );
        }
        catch {
            showMessage(
                "A apărut o eroare de comunicare cu serverul.",
                "danger"
            );
        }
        finally {
            button.disabled = false;
            button.textContent = "Sugerează cu AI";
        }
    });



    button.disabled = false;

});