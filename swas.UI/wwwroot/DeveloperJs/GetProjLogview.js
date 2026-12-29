
$(document).ready(function () {

    // const today = new Date();

    // if (!$("#fromDate").val()) {
    //     $("#fromDate")[0].valueAsDate = today;
    // }

    // if (!$("#toDate").val()) {
    //     $("#toDate")[0].valueAsDate = today;
    // }

    let oldText = "";
    let oldMoment = null;

    const minAllowedDate = moment().subtract(11, 'months').startOf('day');
    const maxAllowedDate = moment().endOf('day');

    if ($('#fromDate').data('DateTimePicker')) {
        $('#fromDate').data('DateTimePicker').destroy();
    }

    $('#fromDate').datetimepicker({
        format: 'DD/MM/YYYY',
        sideBySide: false,
        useCurrent: false,
        minDate: minAllowedDate.clone(),
        maxDate: maxAllowedDate.clone(),
        showClear: false,
        showClose: false
    }).on('dp.show', function () {

        const picker = $(this).data('DateTimePicker');

        oldText = $(this).val();
        oldMoment = picker.date() ? picker.date().clone() : null;

        picker.maxDate(moment().endOf('day'));

        setTimeout(function () {
            const $widget = $('.bootstrap-datetimepicker-widget:visible').last();
            if (!$widget.length) return;

            // add buttons once
            if ($widget.find('.dtp-okcancel').length === 0) {
                $widget.append(`
                <div class="dtp-okcancel">
                    <button type="button" class="btn btn-sm btn-secondary dtp-cancel">Cancel</button>
                    <button type="button" class="btn btn-sm btn-success ms-2 dtp-ok">OK</button>
                </div>
            `);

                // OK
                $widget.on('click', '.dtp-ok', function () {
                    picker.hide();
                });

                // Cancel
                $widget.on('click', '.dtp-cancel', function () {
                    if (oldMoment)
                        picker.date(oldMoment);
                    else
                        picker.clear();
                    $('#fromDate').val(oldText);
                    picker.hide();
                });
            }
        }, 0);
    });

    $('#fromDate').on('keydown', (e) => {
        e.preventDefault();
        return false;
    });

    oldText = "";
    oldMoment = null;

    if ($('#toDate').data('DateTimePicker')) {
        $('#toDate').data('DateTimePicker').destroy();
    }

    $('#toDate').datetimepicker({
        format: 'DD/MM/YYYY',
        sideBySide: false,
        useCurrent: false,
        minDate: minAllowedDate.clone(),
        maxDate: maxAllowedDate.clone(),
        showClear: false,
        showClose: false
    }).on('dp.show', function () {

        const picker = $(this).data('DateTimePicker');

        oldText = $(this).val();
        oldMoment = picker.date() ? picker.date().clone() : null;

        picker.maxDate(moment().endOf('day'));

        setTimeout(function () {
            const $widget = $('.bootstrap-datetimepicker-widget:visible').last();
            if (!$widget.length) return;

            // add buttons once
            if ($widget.find('.dtp-okcancel').length === 0) {
                $widget.append(`
                <div class="dtp-okcancel">
                    <button type="button" class="btn btn-sm btn-secondary dtp-cancel">Cancel</button>
                    <button type="button" class="btn btn-sm btn-success ms-2 dtp-ok">OK</button>
                </div>
            `);

                // OK
                $widget.on('click', '.dtp-ok', function () {
                    picker.hide();
                });

                // Cancel
                $widget.on('click', '.dtp-cancel', function () {
                    if (oldMoment) picker.date(oldMoment);
                    else picker.clear();
                    $('#toDate').val(oldText);
                    picker.hide();
                });
            }
        }, 0);
    });
    $('#toDate').on('keydown', (e) => {
        e.preventDefault();
        return false;
    });    

    // Initialize DataTable only when table has data rows
    if ($("#searchtableProj tr").length > 1) {
        initializeDataTable('#SoftwareType');
    }

    $('#SearchData').click(function (event) {
        event.preventDefault();

        const from = $("#fromDate").val();
        const to = $("#toDate").val();

        if (!from || !to) {
            Swal.fire({
                icon: 'error',
                title: 'Missing Date',
                text: 'Please enter both From and To dates.',
                confirmButtonColor: '#d33'
            });
            return;
        }

        if (moment(from, 'DD/MM/YYYY', true).isAfter(moment(to, 'DD/MM/YYYY', true))) {
            Swal.fire({
                icon: 'error',
                title: 'Invalid Range',
                text: 'From Date must be less than or equal to To Date.',
                confirmButtonColor: '#d33'
            });
            return;
        }

        $('#searchFormProjName').submit();
    });

});
  

