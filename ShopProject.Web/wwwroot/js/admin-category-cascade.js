(function () {
  function fill(select, items, placeholder) {
    if (!select) return;
    const value = select.value;
    select.innerHTML = "";
    const opt0 = document.createElement("option");
    opt0.value = "";
    opt0.textContent = placeholder;
    select.appendChild(opt0);
    (items || []).forEach(function (item) {
      const opt = document.createElement("option");
      opt.value = String(item.id);
      opt.textContent = item.name;
      select.appendChild(opt);
    });
    if (value && Array.from(select.options).some(function (o) { return o.value === value; })) {
      select.value = value;
    }
  }

  function init() {
    const form = document.querySelector("[data-category-cascade]");
    if (!form) return;

    let tree = [];
    try {
      const el = document.getElementById("categoryTreeData");
      tree = JSON.parse(el ? el.textContent : "[]");
    } catch (_) {
      tree = [];
    }

    const root = form.querySelector("#pickRoot");
    const brand = form.querySelector("#pickBrand");
    const series = form.querySelector("#pickSeries");
    const leaf = form.querySelector("#CategoryId");
    if (!root || !brand || !series || !leaf) return;

    fill(root, tree, "Choose category…");

    function brandsOf(rootId) {
      const r = tree.find(function (x) { return String(x.id) === String(rootId); });
      return r ? r.brands || [] : [];
    }

    function seriesOf(rootId, brandId) {
      const b = brandsOf(rootId).find(function (x) { return String(x.id) === String(brandId); });
      return b ? b.series || [] : [];
    }

    function syncLeafFromCascade() {
      const seriesVal = series.value;
      const brandVal = brand.value;
      const rootVal = root.value;
      const next = seriesVal || brandVal || rootVal || "";
      if (next && leaf.querySelector('option[value="' + next + '"]')) {
        leaf.value = next;
      }
    }

    function onRoot() {
      const brands = brandsOf(root.value);
      fill(brand, brands, brands.length ? "Choose brand…" : "No brands");
      brand.disabled = !root.value || brands.length === 0;
      fill(series, [], "Choose series…");
      series.disabled = true;
      syncLeafFromCascade();
    }

    function onBrand() {
      const list = seriesOf(root.value, brand.value);
      fill(series, list, list.length ? "Choose series…" : "No series (use brand)");
      series.disabled = !brand.value || list.length === 0;
      syncLeafFromCascade();
    }

    function onSeries() {
      syncLeafFromCascade();
    }

    root.addEventListener("change", onRoot);
    brand.addEventListener("change", onBrand);
    series.addEventListener("change", onSeries);

    // Prefill from data attributes (edit) or from current leaf value.
    const preRoot = form.getAttribute("data-selected-root");
    const preBrand = form.getAttribute("data-selected-brand");
    const preSeries = form.getAttribute("data-selected-series");

    if (preRoot) {
      root.value = String(preRoot);
      onRoot();
      if (preBrand) {
        brand.value = String(preBrand);
        onBrand();
        if (preSeries) {
          series.value = String(preSeries);
          onSeries();
        }
      }
    } else if (leaf.value) {
      // Infer cascade from leaf option path is hard; leave cascade empty until user picks.
    }
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
  document.addEventListener("admin:modal-content-loaded", init);
})();
