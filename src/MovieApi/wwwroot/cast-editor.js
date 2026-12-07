document.addEventListener("click", event => {
    const button = event.target.closest("button[data-cast-add], button[data-cast-remove]");
    if (!button) {
        return;
    }

    const editor = button.closest("[data-cast-editor]");
    const rows = editor.querySelector("[data-cast-rows]");
    if (button.hasAttribute("data-cast-add")) {
        const row = editor.querySelector("template").content.cloneNode(true);
        rows.append(row);
        rows.lastElementChild.querySelector("select").focus();
    } else {
        button.closest("[data-cast-row]").remove();
        editor.querySelector("[data-cast-add]").focus();
    }

    Array.from(rows.children).forEach((row, index) => {
        row.querySelector("[data-cast-actor]").name = `Cast[${index}].ActorId`;
        row.querySelector("[data-cast-role]").name = `Cast[${index}].Role`;
    });
});
