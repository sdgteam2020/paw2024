$(document)
    .off("submit.unitDetails", "#addNewForm")
    .on("submit.unitDetails", "#addNewForm", function (e) {

        e.preventDefault();
      
        const $form = $(this);
        const $button = $form.find("#AddlDetails");

        if ($button.prop("disabled")) {
            return;
        }

        if (typeof $form.valid === "function" && !$form.valid()) {
            return;
        }

        $.ajax({
            url: $form.attr("action"),
            type: "POST",
            data: $form.serialize(),
            dataType: "json",

            headers: {
                "X-Requested-With": "XMLHttpRequest"
            },

            beforeSend: function () {
                $button.prop("disabled", true);
                $button.text("Saving...");
            },

            success: function (response) {

                if (response.status === true) {

                    const modalElement = document.getElementById("UnitAdd");

                    if (modalElement) {

                        const modal = bootstrap.Modal.getInstance(modalElement);

                        if (modal) {
                            modal.hide();
                        }
                    }

                    $form[0].reset();

                    // Reset Select2 dropdown
                    $form.find(".select2-susno")
                        .val("")
                        .trigger("change");

                    Swal.fire({
                        icon: "success",
                        title: "Success",
                        text: response.message
                    });

                } else {

                    Swal.fire({
                        icon: "warning",
                        title: "Warning",
                        text: response.message
                    });
                }
            },

            error: function (xhr) {

                console.error("Save Unit Error:", xhr);

                Swal.fire({
                    icon: "error",
                    title: "Error",
                    text: "Something went wrong."
                });
            },

            complete: function () {
                $button.prop("disabled", false);
                $button.text("Save");
            }
        });

    });
$('.controlvalidation').on('keyup', function () {
    ValInData(this);
})


    function ValInData(input) {
        let regex = /[^a-zA-Z0-9/ ]/g;
        input.value = input.value.replace(regex, "");
    }
