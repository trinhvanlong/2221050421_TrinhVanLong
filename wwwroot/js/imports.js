(() => {
  "use strict";
  if (!window.jQuery) return;
  const token = () => $('#antiforgeryTokenForm input[name="__RequestVerificationToken"]').val();
  const notify = (message, error = false) => document.dispatchEvent(new CustomEvent("crud:toast", { detail: { message, error } }));
  const modalContent = () => $("#crudModalContent");

  $(document).on("submit", "form[data-import-preview]", function (event) {
    event.preventDefault();
    const form = this;
    const button = form.querySelector('[type="submit"]');
    const label = button.textContent;
    button.disabled = true;
    button.textContent = "Đang phân tích...";
    $.ajax({
      url: form.action,
      method: "POST",
      data: new FormData(form),
      processData: false,
      contentType: false,
      headers: { RequestVerificationToken: token() }
    })
      .done((html) => modalContent().html(html))
      .fail((xhr) => {
        const error = xhr.responseJSON?.message || "Không thể phân tích workbook.";
        notify(error, true);
      })
      .always(() => {
        if (button.isConnected) {
          button.disabled = false;
          button.textContent = label;
        }
      });
  });

  $(document).on("submit", "form[data-import-confirm]", function (event) {
    event.preventDefault();
    const form = this;
    const button = form.querySelector('[type="submit"]');
    button.disabled = true;
    $.ajax({
      url: form.action,
      method: "POST",
      data: $(form).serialize(),
      headers: { RequestVerificationToken: token() }
    })
      .done((response) => {
        if (!response?.success) {
          notify(response?.message || "Import không thành công.", true);
          return;
        }
        bootstrap.Modal.getOrCreateInstance(document.getElementById("crudModal")).hide();
        notify(response.message);
        window.location.reload();
      })
      .fail((xhr) => notify(xhr.responseJSON?.message || "Import không thành công.", true))
      .always(() => { if (button.isConnected) button.disabled = false; });
  });
})();
