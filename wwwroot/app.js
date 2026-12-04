const pageSize = 10;
const state = { page: 1, total: 0, search: "", controller: null, editingId: null, debounce: null };
const $ = (selector) => document.querySelector(selector);

async function api(url, options = {}) {
  const response = await fetch(url, { headers: { "Content-Type": "application/json", ...options.headers }, ...options });
  const body = await response.json();
  if (!response.ok || body.error) throw new Error(body.error?.message ?? `Request failed (${response.status}).`);
  return body.data;
}

async function loadItems() {
  state.controller?.abort();
  const controller = new AbortController();
  state.controller = controller;
  const params = new URLSearchParams({ page: state.page, pageSize, search: state.search });
  $("#status").textContent = "Loading inventory…";
  try {
    const result = await api(`/api/items?${params}`, { signal: controller.signal });
    if (controller.signal.aborted) return;
    state.total = result.totalCount;
    renderItems(result.items);
    $("#total-count").textContent = result.totalCount;
    const pages = Math.max(1, Math.ceil(result.totalCount / pageSize));
    $("#page-label").textContent = `Page ${state.page} of ${pages}`;
    $("#previous").disabled = state.page <= 1;
    $("#next").disabled = state.page >= pages;
    $("#status").textContent = result.totalCount ? "" : "No products match your search.";
  } catch (error) {
    if (error.name !== "AbortError") $("#status").textContent = error.message;
  }
}

function renderItems(items) {
  const body = $("#items");
  body.replaceChildren();
  const fragment = document.createDocumentFragment();
  for (const item of items) {
    const row = document.createElement("tr");
    const name = document.createElement("td");
    name.className = "product-name";
    name.textContent = item.name;
    const sku = document.createElement("td");
    sku.className = "sku";
    sku.textContent = item.sku;
    const quantity = document.createElement("td");
    quantity.className = "quantity";
    quantity.textContent = item.quantity;
    if (item.quantity <= 5) {
      const badge = document.createElement("span");
      badge.className = "low-stock";
      badge.textContent = item.quantity === 0 ? "Out of stock" : "Low stock";
      quantity.append(" ", badge);
    }
    const price = document.createElement("td");
    price.textContent = new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(item.unitPrice);
    const actions = document.createElement("td");
    actions.className = "row-actions";
    actions.append(actionButton("Edit", "edit", item.id), actionButton("Delete", "delete", item.id));
    row.append(name, sku, quantity, price, actions);
    fragment.append(row);
  }
  body.append(fragment);
}

function actionButton(label, action, id) {
  const button = document.createElement("button");
  button.type = "button";
  button.className = `text-button ${action === "delete" ? "delete" : ""}`;
  button.dataset.action = action;
  button.dataset.id = id;
  button.textContent = label;
  return button;
}

function resetForm() {
  state.editingId = null;
  $("#item-form").reset();
  $("#item-id").value = "";
  $("#quantity").value = "0";
  $("#unit-price").value = "0.00";
  $("#form-heading").textContent = "Add a product";
  $("#save").textContent = "Add product";
  $("#cancel-edit").classList.add("hidden");
  $("#form-message").textContent = "";
}

$("#search").addEventListener("input", (event) => {
  clearTimeout(state.debounce);
  state.debounce = setTimeout(() => {
    state.search = event.target.value.trim();
    state.page = 1;
    loadItems();
  }, 250);
});

$("#previous").addEventListener("click", () => { state.page--; loadItems(); });
$("#next").addEventListener("click", () => { state.page++; loadItems(); });
$("#cancel-edit").addEventListener("click", resetForm);

$("#items").addEventListener("click", async (event) => {
  const button = event.target.closest("button[data-action]");
  if (!button) return;
  try {
    if (button.dataset.action === "edit") {
      const item = await api(`/api/items/${button.dataset.id}`);
      state.editingId = item.id;
      $("#name").value = item.name;
      $("#sku").value = item.sku;
      $("#quantity").value = item.quantity;
      $("#unit-price").value = item.unitPrice;
      $("#form-heading").textContent = "Edit product";
      $("#save").textContent = "Save changes";
      $("#cancel-edit").classList.remove("hidden");
      $("#form-message").textContent = "";
      $("#name").focus();
    } else if (confirm("Delete this inventory item?")) {
      await api(`/api/items/${button.dataset.id}`, { method: "DELETE" });
      if (state.page > 1 && (state.page - 1) * pageSize >= state.total - 1) state.page--;
      await loadItems();
    }
  } catch (error) {
    $("#form-message").textContent = error.message;
  }
});

$("#item-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const payload = {
    name: $("#name").value.trim(), sku: $("#sku").value.trim(),
    quantity: Number($("#quantity").value), unitPrice: Number($("#unit-price").value)
  };
  const editingId = state.editingId;
  $("#save").disabled = true;
  $("#form-message").textContent = "";
  try {
    await api(editingId ? `/api/items/${editingId}` : "/api/items", {
      method: editingId ? "PUT" : "POST", body: JSON.stringify(payload)
    });
    resetForm();
    state.page = 1;
    await loadItems();
  } catch (error) {
    $("#form-message").textContent = error.message;
  } finally {
    $("#save").disabled = false;
  }
});

loadItems();
