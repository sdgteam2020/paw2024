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

            beforeSend: function () {
                $button.prop("disabled", true);
                $button.text("Saving...");
            },

            success: function (response) {

                if (response.status === true) {

                    const modal = bootstrap.Modal.getInstance(
                        document.getElementById("UnitAdd")
                    );

                    if (modal) {
                        modal.hide();
                    }

                    $form[0].reset();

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
 
    
        
         function populateCorpsDropdown(selectElement) {
        let selectedCommandId = $(selectElement).val();
       
            $.ajax({
                url: "/Ddl/ddlCorps",
                data: { Command: selectedCommandId },
                type: "GET",
                dataType: "json",
                success: function (result) {

                    if (result.length > 0) {
                        let list = "";


                        list = '<option value="0">---- Select  ----</option>';

                        for (let j = 0; j < result.length; j++) {


                            list += '<option value=' + result[j].corpsid + '>' + result[j].corpsname + '</option>';
                        }



                        $('#CorpsId').html(list);

                        $('#CorpsId').val($('#addNewForm').html());
                        $("#CorpsId").val("0");

                    }
                    else {
                        let list = "";
                        list = '<option value="0" selected="true">---- Select ----</option>';

                        $('#CorpsId').html(list).selectedCommandId;

                        $('#CorpsId').val($('#addNewForm').html());

                        $("#CorpsId").val("0");

                    }

                }
            });
        };

    


    function ValInData(input) {
        let regex = /[^a-zA-Z0-9/ ]/g;
        input.value = input.value.replace(regex, "");
    }

    $(document).ready(function () {
        $('.dropdownsearch').select2();
    });
