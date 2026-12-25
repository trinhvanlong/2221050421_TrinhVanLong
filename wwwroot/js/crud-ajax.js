(() => {
  "use strict";

  const modalElement = document.getElementById("crudModal");
  if (!modalElement || !window.jQuery || !window.bootstrap) return;

  const $modal = $("#crudModal");
  const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
  const token = () => $('#antiforgeryTokenForm input[name="__RequestVerificationToken"]').val();

  function toast(message, isError = false) {
    const element = document.createElement("div");
    element.className = `toast align-items-center text-bg-${isError ? "danger" : "success"} border-0`;
    element.setAttribute("role", "status");
    element.innerHTML = `<div class="d-flex"><div class="toast-body"></div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Đóng"></button></div>`;
    element.querySelector(".toast-body").textContent = message;
    document.getElementById("toastRegion").append(element);
    const instance = bootstrap.Toast.getOrCreateInstance(element, { delay: 4000 });
    element.addEventListener("hidden.bs.toast", () => element.remove(), { once: true });
    instance.show();
  }

  function renderErrors(errors) {
    const list = Array.isArray(errors) ? errors : Object.values(errors || {}).flat();
    const summary = document.createElement("div");
    summary.className = "alert alert-danger";
    summary.setAttribute("role", "alert");
    const heading = document.createElement("strong");
    heading.textContent = "Vui lòng kiểm tra lại thông tin:";
    const items = document.createElement("ul");
    items.className = "mb-0 mt-2";
    list.forEach((error) => {
      const item = document.createElement("li");
      item.textContent = typeof error === "string" ? error : error.errorMessage || error.message || "Giá trị không hợp lệ.";
      items.append(item);
    });
    summary.append(heading, items);
    const form = $modal.find("form").first();
    if (form.length) form.prepend(summary);
    else $("#crudModalContent").prepend(summary);
  }

  function loadIntoModal(url, title) {
    if (!url) return;
    $("#crudModalContent").html('<div class="modal-body text-center py-5"><div class="spinner-border text-primary" role="status"><span class="visually-hidden">Đang tải...</span></div></div>');
    if (title) $("#crudModalTitle").text(title);
    modal.show();
    $.get(url)
      .done((html) => $("#crudModalContent").html(html))
      .fail((xhr) => {
        $("#crudModalContent").html('<div class="modal-body"><div class="alert alert-danger mb-0">Không thể tải biểu mẫu. Vui lòng thử lại.</div></div>');
        toast(xhr.responseJSON?.message || "Không thể tải biểu mẫu.", true);
      });
  }

  function reloadTable(trigger) {
    const refreshUrl = trigger?.dataset.refreshUrl || document.getElementById("crudTableContainer")?.dataset.refreshUrl;
    if (!refreshUrl) {
      window.location.reload();
      return;
    }
    $.get(refreshUrl, { ...$("#crudFilterForm").serializeArray().reduce((result, item) => {
      result[item.name] = item.value;
      return result;
    }, {}) })
      .done((html) => $("#crudTableContainer").html(html))
      .fail((xhr) => {
        toast(xhr.responseJSON?.message || "Không thể cập nhật danh sách.", true);
      });
  }

  $(document).on("click", "[data-crud-url]", function () {
    loadIntoModal(this.dataset.crudUrl, this.dataset.modalTitle);
  });

  $(document).on("submit", "form[data-ajax-form]", function (event) {
    event.preventDefault();
    const form = this;
    const submitButton = form.querySelector('[type="submit"]');
    const originalText = submitButton?.textContent;
    if (submitButton) {
      submitButton.disabled = true;
      submitButton.textContent = "Đang lưu...";
    }
    $.ajax({
      url: form.action,
      method: form.method || "POST",
      data: new FormData(form),
      processData: false,
      contentType: false,
      headers: { RequestVerificationToken: token() }
    })
      .done((response) => {
        if (typeof response === "string") {
          $("#crudModalContent").html(response);
          return;
        }
        if (!response || response.success !== true) {
          if (response?.html) $("#crudModalContent").html(response.html);
          renderErrors(response?.errors || [response?.message || "Không thể lưu dữ liệu."]);
          return;
        }
        modal.hide();
        toast(response.message || "Đã lưu dữ liệu.");
        reloadTable(form);
      })
      .fail((xhr) => {
        const response = xhr.responseJSON;
        if (xhr.responseText && xhr.getResponseHeader("content-type")?.includes("text/html")) {
          $("#crudModalContent").html(xhr.responseText);
          return;
        }
        if (response?.html) $("#crudModalContent").html(response.html);
        renderErrors(response?.errors || [response?.message || "Đã xảy ra lỗi khi lưu dữ liệu."]);
      })
      .always(() => {
        if (submitButton?.isConnected) {
          submitButton.disabled = false;
          submitButton.textContent = originalText;
        }
      });
  });

  $(document).on("click", "[data-crud-delete-url]", async function () {
    const button = this;
    const confirmed = window.Swal
      ? (await Swal.fire({ title: "Xác nhận xóa?", text: button.dataset.confirmMessage || "Dữ liệu đã xóa không thể khôi phục.", icon: "warning", showCancelButton: true, confirmButtonText: "Xóa", cancelButtonText: "Hủy", confirmButtonColor: "#c43b4d" })).isConfirmed
      : window.confirm(button.dataset.confirmMessage || "Bạn có chắc chắn muốn xóa dữ liệu này?");
    if (!confirmed) return;

    $.ajax({
      url: button.dataset.crudDeleteUrl,
      method: "POST",
      headers: { RequestVerificationToken: token() }
    })
      .done((response) => {
        if (!response || response.success !== true) {
          toast(response?.message || "Không thể xóa dữ liệu.", true);
          return;
        }
        toast(response.message || "Đã xóa dữ liệu.");
        reloadTable(button);
      })
      .fail((xhr) => toast(xhr.responseJSON?.message || "Đã xảy ra lỗi khi xóa dữ liệu.", true));
  });

  $(document).on("click", "[data-crud-refresh]", function () {
    reloadTable(this);
  });

  $(document).on("click", "[data-crud-post-url]", async function () {
    const button = this;
    let data = {};
    if (button.dataset.requiresReason === "true") {
      if (window.Swal) {
        const result = await Swal.fire({
          title: "Lý do từ chối",
          input: "textarea",
          inputPlaceholder: "Nhập lý do cụ thể để sinh viên cập nhật hồ sơ...",
          inputValidator: (value) => value?.trim() ? undefined : "Vui lòng nhập lý do.",
          showCancelButton: true,
          confirmButtonText: "Từ chối hồ sơ",
          cancelButtonText: "Hủy",
          confirmButtonColor: "#c43b4d"
        });
        if (!result.isConfirmed) return;
        data.reason = result.value.trim();
      } else {
        const reason = window.prompt("Nhập lý do từ chối:");
        if (!reason?.trim()) return;
        data.reason = reason.trim();
      }
    } else {
      const confirmed = window.Swal
        ? (await Swal.fire({ title: "Phê duyệt chứng chỉ?", icon: "question", showCancelButton: true, confirmButtonText: "Phê duyệt", cancelButtonText: "Hủy" })).isConfirmed
        : window.confirm("Phê duyệt và công nhận chuẩn đầu ra?");
      if (!confirmed) return;
    }

    button.disabled = true;
    $.ajax({
      url: button.dataset.crudPostUrl,
      method: "POST",
      data,
      headers: { RequestVerificationToken: token() }
    })
      .done((response) => {
        if (!response || response.success !== true) {
          toast(response?.message || "Không thể hoàn tất thao tác.", true);
          return;
        }
        toast(response.message || "Đã cập nhật trạng thái.");
        reloadTable(button);
      })
      .fail((xhr) => toast(xhr.responseJSON?.message || "Đã xảy ra lỗi khi cập nhật trạng thái.", true))
      .always(() => { if (button.isConnected) button.disabled = false; });
  });

  document.addEventListener("crud:open", (event) => loadIntoModal(event.detail?.url, event.detail?.title));
  document.addEventListener("crud:toast", (event) => toast(event.detail?.message || "Hoàn tất.", event.detail?.error === true));
})();
