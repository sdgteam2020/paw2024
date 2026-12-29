function fixCommentTable() {
    if ($.fn.DataTable.isDataTable('#Comment')) {
        const table = $('#Comment').DataTable();

        if (table.column(0).visible()) {
            table.column(0).visible(false, false);
        }

        table.columns.adjust().draw(false);
    }
}
// Handle every new DataTable initialization
$(document).on('init.dt', '#Comment', function () {
    fixCommentTable();
});

// Handle an already initialized DataTable
$(document).ready(function () {
    fixCommentTable();
});

$(document).ready(function () {

    $('#appt').select2({
        placeholder: '-- Select Appointment --',
        allowClear: true,
        width: '100%',
        minimumResultsForSearch: 0,
        dropdownParent: $('#appt').closest('.modal').length
            ? $('#appt').closest('.modal')
            : $(document.body)
    });
    $('#edit_Appt').select2({
        placeholder: '-- Select Appointment --',
        allowClear: true,
        width: '100%',
        minimumResultsForSearch: 0,
        dropdownParent: $('#edit_Appt').closest('.modal').length
            ? $('#edit_Appt').closest('.modal')
            : $(document.body)
    });


   
    initializeDataTable('#WhitelistedTable');
    const requestIncrementWithDomainId = {
        method: "POST",
        redirect: "follow"
    };
    $(document).on('click', '[data-cancel="true"]', function () {
        cancelModal(this);
    });


  
    $("#ddlUnitId").change(function () {
        let selectedMode = $(this).val();
    });
    $("#projunderprocess").click(function () {

       
        $("#ProjunderprocessModal").modal('show');
        
    });
    $("#projWhiteListed").click(function () {


        $("#ProjWhiteListedProjectModal").modal('show');

    });

    $('#WhitelistedTable tbody').on('click', '.EditWhiteListedProj', function (e) {
        e.preventDefault();
       
        let id = $(this).data('id');
        let encrypteid = encryptData(id);
      
        $('#WhiteListedProjectDetail').modal('hide');

        $.ajax({
            url: '/Home/GetWhiteListedProjectById',
            type: 'GET',
            data: { ids: encrypteid },
            success: function (response) {
                let data = response.data;
                if (data) {
                    $('#edit_Id').val(data.id);
                    $('#edit_ProjName').val(data.projName);

                    let hostedOnMap = {
                        "1": "LAN",
                        "2": "ADN",
                        "3": "Internet",
                        "4": "Standalone"
                    };

                    let hostedOnVal = data.mHostTypeId ? data.mHostTypeId.toString() : "";
                    $('#edit_HostedOn').val(hostedOnVal);

                    if ($('#edit_HostedOn').val() != hostedOnVal) {
                        $('#edit_HostedOn option').each(function () {
                            if ($(this).val() == hostedOnVal) {
                                $(this).prop('selected', true);
                            } else {
                                $(this).prop('selected', false);
                            }
                        });
                    }
                 $('#edit_Appt').val(
    $('#edit_Appt option').filter(function () {
        return $(this).text().trim() === data.appt;
    }).val()
).trigger('change');
                    $('#edit_Sponser').val(data.fmn);
                    $('#edit_TelNo').val(data.contactNo);
                    $('#edit_Clearance').val(data.clearence ? data.clearence.substring(0, 10) : '');
                    $('#edit_Cert').val(data.certNo);
                    $('#edit_ValidUpto').val(data.validUpto ? data.validUpto.substring(0, 10) : '');
                    $('#edit_Remarks').val(data.remarks);

                    $('#EditWhiteListedProjectModal').modal('show');
                }
            },
            error: function () {
                alert('Failed to fetch project details.');
            }
        });
    })
    $('#editWhiteListedForm').submit(function (e) {
        e.preventDefault();         
        let plainData = $('#editWhiteListedForm').serialize();
        
        $.ajax({
            url: '/Home/UpdateWhiteListedProject', 
            type: 'POST',
            data: plainData,
            success: function (data) {
                if (data == 1) {
                    
                    Swal.fire({
                        title: 'Success!',
                        text: 'Updated Successfully',
                        icon: 'success',
                        timer: 3000,             
                        timerProgressBar: true,
                        showConfirmButton: false, 
                        willClose: () => {
                            $('#EditWhiteListedProjectModal').modal('hide');
                            location.reload();
                        }
                    });
                }
                else
                {
                    Swal.fire({
                        title: 'Error!',
                        text: 'Update Failde!',
                        icon: 'error',
                        timer: 2000,
                        confirmButtonText: 'OK'
                    });
                }                
            },
            error: function () {
                Swal.fire({
                    title: 'Error!',
                    text: 'Something went wrong!',
                    icon: 'error',
                    confirmButtonText: 'OK'
                });
            }
        });
    });

});


function ValInData(input) {
    let regex = /[^a-zA-Z0-9/ ]/g;
    input.value = input.value.replace(regex, "");
}


$('#ProcessId').on('click', function(){
    ButtonClick();
})

function ButtonClick() {
    
    let ButtonText = $('#ProcessId').data('button-text');
    let flag = $('#ProcessId').data('flag');
   

    if (ButtonText === 'Sign In' &&flag === 'True') {
        let signInUrl = '/Home/Index';
        window.location.href = signInUrl;
    }
    else {
        if (ButtonText === 'Sign Up') {
            let signUpUrl = '/Identity/Account/Register';
            window.open(signUpUrl, '_blank');
        }
        else {
            Swal.fire({
                title: 'Warning!',
                
                html: `Contact DDGIT for Necessary Admin Approval<br><strong>(Tele No:</strong> 39865, 20862706)`,
                icon: 'warning',
                confirmButtonColor: '#ffc107',
                confirmButtonText: 'OK'
            }).then((result) => {
                if (result.isConfirmed) {
                    $.ajax({
                        url: '/Home/ClearSession', // The server-side action to clear the session
                        type: 'POST',
                        success: function () {
                            let signUpUrl = '/Identity/Account/Login';
                            window.open(signUpUrl, '_self'); // Open login in the same window or tab
                        },
                        error: function () {
                            Swal.fire({
                                title: 'Error!',
                                html: `Contact DDGIT for Necessary Admin Approval<br><strong>(Tele No:</strong> 39865, 20862706)`,
                                icon: 'error',
                                confirmButtonText: 'OK'
                            });
                        }
                    });
                }
            });
            return false;
        }

    }
}

$("#telNo").on("keypress", function () {
    let input = $(this).val();
    input = input.replace(/\D/g, '');
    if (input.length > 10) {
        input = input.substring(0, 10);
    }

    $(this).val(input);
});
$("#telNo").on("keypress", function (e) {
    let charCode = e.which ? e.which : e.keyCode;
    if (charCode < 48 || charCode > 57) {
        e.preventDefault();
        $(this).siblings(".invalid-feedback")
            .text("Only Numbers are allowd.")
            .show();
    }

    else {
        $(this).siblings(".invalid-feedback")
            .text("Only Numbers are allowd.")
            .hide();
    }
});
let validPattern = /^[a-zA-Z0-9 ]*$/;




$('.form-control').keypress(function (e) {
  
    let keyCode = e.which;
    if ((keyCode >= 65 && keyCode <= 90) || (keyCode >= 97 && keyCode <= 122) || (keyCode >= 48 && keyCode <= 57) || (keyCode == 32)) {
        $(this).siblings(".invalid-feedback").hide();
        return true; // Allow the keypress
    } else {

        if (keyCode == 46 || keyCode == 44 || keyCode == 40 || keyCode == 41 || keyCode == 45 || keyCode == 58 || keyCode == 47 || keyCode == 13 || keyCode == 38)

            return true; // Allow the keypress
        else {
            $(this).siblings(".invalid-feedback")
                .text("Special characters are not allowed.")
                .show();
            return false; // Block the keypress
        }

    }
  
});

$("#hostedOn,  #certNo, #remarks, #appt").on("input", function () {
    let currentVal = $(this).val();
    let maxLength = 200;
    if ($(this).attr('id') === 'remarks') {
        maxLength = 500;
    }

    if (!validPattern.test(currentVal)) {
        $(this).val(currentVal.replace(/[^a-zA-Z0-9 ]/g, ""));
        $(this).siblings(".invalid-feedback")
            .text("Special characters are not allowed.")
            .show();
    }
    else if (currentVal.length > maxLength) {
      let  isValid = false;

        $(this).addClass("is-invalid");
        $(this).siblings(".invalid-feedback")
            .text("Cannot exceed " + maxLength + " characters.")
            .show();

    }

    else {
        $(this).siblings(".invalid-feedback").hide();
    }
    $("input[required], textarea[required]").on("input", function () {
        let maxLength = 200;
        if ($(this).attr('id') === 'remarks') {
            maxLength = 500;
        }

        let value = $(this).val();

        if (value && value.trim() !== "" && value.length <= maxLength) {
            $(this).removeClass("is-invalid");
            $(this).siblings(".invalid-feedback").hide();
        }
    });
});


$(document).ready(function () {

    const $form = $("#WhiteListForm");
    const $saveButton = $("#btn_Save");

    // Required field validation
    function validateField(element) {

        const $field = $(element);
        const value = String($field.val() ?? "");
        const fieldId = $field.attr("id");

        const maxLength = fieldId === "remarks" ? 500 : 200;

        let errorMessage = "";

        if (value.trim() === "") {

            errorMessage = fieldId === "appt"
                ? "Please select an appointment."
                : "This field is required.";

        } else if (value.length > maxLength) {

            errorMessage = "Cannot exceed "
                + maxLength + " characters.";
        }

        const isInvalid = errorMessage !== "";

        // Apply validation to normal fields
        $field.toggleClass("is-invalid", isInvalid);

        $field.attr("aria-invalid", isInvalid ? "true" : "false");

        // Apply validation to Select2 dropdown
        if ($field.hasClass("select2-hidden-accessible")) {

            $field
                .next(".select2-container")
                .find(".select2-selection")
                .toggleClass("is-invalid", isInvalid);
        }

        // Show or hide validation message
        $field
            .siblings(".invalid-feedback")
            .text(errorMessage)
            .toggleClass("d-block", isInvalid);

        return !isInvalid;
    }


    // Validate fields while typing or changing values
    $form.on(
        "input change",
        "input[required], select[required], textarea[required]",
        function () {

            validateField(this);

        }
    );


    // Form submission
    $form.on("submit", function (e) {

        e.preventDefault();
        debugger;
        let isValid = true;

        // Validate only WhiteListForm fields
        $form.find(
            "input[required], select[required], textarea[required]"
        ).each(function () {

            if (!validateField(this)) {

                isValid = false;

            }

        });


        if (!isValid) {

            return;

        }


        // Prepare form data
        const formData = {

            ProjName: $("#swName").val().trim(),

            mHostTypeId: $("#hostedOn").val(),

            appt: $("#appt option:selected").text().trim(),

            Fmn: $("#sponsor").val(),

            ContactNo: $("#telNo").val().trim(),

            Clearence: $("#clearanceDate").val(),

            CertNo: $("#certNo").val().trim(),

            ValidUpto: $("#validUpto").val(),

            Remarks: $("#remarks").val().trim(),

            __RequestVerificationToken: $form
                .find('input[name="__RequestVerificationToken"]')
                .val()

        };


        // Save whitelist details
        $.ajax({

            url: "/Home/SaveWhiteList",

            type: "POST",

            data: formData,

            beforeSend: function () {

                $saveButton.prop("disabled", true);
                $saveButton.text("Saving...");

            },

            success: function (response) {

                $("#WhiteListedProjectDetail .modal-content")
                    .css("filter", "");

                $("#WhiteListModal").modal("hide");

                Swal.fire({

                    title: "Success",

                    text: response.message,

                    icon: "success",

                    confirmButtonText: "OK"

                }).then(function () {

                    location.reload();

                });

            },

            error: function (xhr, status, error) {

                console.error("Status Code:", xhr.status);
                console.error("Status Text:", xhr.statusText);
                console.error("Response:", xhr.responseText);
                console.error("Error:", error);

                const errorMessage =
                    xhr.responseJSON?.message ||
                    xhr.statusText ||
                    "An error occurred while saving the details.";

                Swal.fire({
                    title: "Error " + xhr.status,
                    text: errorMessage,
                    icon: "error"
                });
            }, 

            complete: function () {

                $saveButton.prop("disabled", false);
                $saveButton.text("Save");

            }

        });

    });

});
function cancelModal(button) {
    $('#WhiteListModal').modal('hide');
    $('#WhiteListForm')[0].reset();
}

$(document).ready(function () {
    $(document).on('click', function () {
        setTimeout(function () {

        if ($('#WhiteListModal').is(':hidden')) {


            $('#WhiteListedProjectDetail .modal-content').css('filter', '');
        }
        },200)
        
    });

    $('#WhiteListedProjectDetail .modal-content').on('click', function (e) {
        e.stopPropagation(); // prevent closing when clicking inside modal
    });
});

$(document).ready(function () {
    $("#CommentProject").autocomplete({
        source: function (request, response) {
            let query = request.term;   
         
            if (query.length > 2) { // Only trigger search when length > 3
                $.ajax({
                    url: '/Projects/FindProjectForComment',
                    type: 'POST',
                    data: {
                        searchQuery: query
                    },
                    success: function (data) {
                        if (data && data.length > 0) {
                            response(data.map(function (item) {
                                return {
                                    label: item.projectName,   // Displayed text in the dropdown
                                    value: item.projectName,   // Value when selected
                                    encyId: item.encyID,
                                    projid: item.projId,
                                    psmid: item.psmId,
                                    stkholder: item.stakeholder,
                                    timeStamp: item.timeStamp,
                                    statusId: item.stkStatusId,
                                    adminApprovalStatus: item.adminApprovalStatus
                                };
                            }));
                        }

                    },
                    error: function (error) {
                        console.error('Error fetching project names:', error);
                    }
                });
            }
        },
        minLength: 3, // Minimum characters before search is triggered
        select: function (event, ui) {
            let selectedOption = ui.item;

            let date = new Date(selectedOption.timeStamp);
            let formattedDate =
                ("0" + date.getDate()).slice(-2) + '-' +
                ("0" + (date.getMonth() + 1)).slice(-2) + '-' +
                date.getFullYear() + ' ' +
                ("0" + date.getHours()).slice(-2) + ':' +
                ("0" + date.getMinutes()).slice(-2) + ':' +
                ("0" + date.getSeconds()).slice(-2);
            let statusText = "";
            let buttonClass = "";

            if (selectedOption.statusId == 1) {
                statusText = "Accepted";
                buttonClass = "btn-success";
            } else if (selectedOption.statusId == 5) {
                statusText = "Info";
                buttonClass = "btn-success";
            } else if (selectedOption.statusId == 2) {
                statusText = "Obsn";
                buttonClass = "btn-warning";
            } else if (selectedOption.statusId == 3) {
                statusText = "Rejected";
                buttonClass = "btn-danger";
            } else {
                statusText = "Pending";
                buttonClass = "btn-danger";
            }
            let newRow = `
            <tr class="cmntrow">
                <td class='noExport'><span class='noExport d-none' id='spnProjId'>${selectedOption.projid}</span><span class='noExport d-none' id='spnpsmId'>${selectedOption.psmid}</span><span class='noExport d-none' id='DateType'>${selectedOption.adminApprovalStatus}</span></td>
                <td class="noExport text-center na-column"></td>
                <td class="s-no-column text-center">${1}</td>
                <td class="text-center">${selectedOption.projid}</td>
                <td class='align-middle'>
                    <a href='/Projects/ProjHistory?EncyID=${encodeURIComponent(selectedOption.encyId)}'>
                        <span id='projectNameforcomment' class='projNameDetail'>${selectedOption.value}</span>
                    </a>
                </td>
                <td>${selectedOption.stkholder}</td>
                <td>${formattedDate}</td>
                <td>${statusText}</td>
                <td class="align-middle">
                    <span id="btnedit">
                        <button  type="button" class="cls-btncomment btn-icon btn-round tbncmnt ${buttonClass} mr-1">
                            <i class="fas fa-comment"></i>
                        </button>
                    </span>
                </td>
            </tr>
        `;



            if ($.fn.DataTable.isDataTable('#Comment')) {
                const table = $('#Comment').DataTable();

                table.clear();
                table.row.add($(newRow)[0]);

                table.column(0).visible(false); // Hide extra column

                table.columns.adjust().draw(false);
            } else {
                $("#DetailBody").html(newRow);
            }
            setTimeout(() => {
                $("#CommentProject").val('');
            }, 0);
        }
    });

})



window.addEventListener("load", () => {
    const cards = document.querySelectorAll(".fade-card");

    cards.forEach((card, index) => {
        setTimeout(() => {
            card.classList.add("show");
        }, index * 300); // stagger effect
    });
});